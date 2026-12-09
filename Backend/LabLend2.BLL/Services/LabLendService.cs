using LabLend2.BLL.Contracts;
using LabLend2.DAL.Entities;
using LabLend2.DAL.Interfaces;
using LabLend2.BLL.Interfaces;
using LabLend2.DAL.Views;

namespace LabLend2.BLL.Services;

public sealed class LabLendService(ILabLendData data, TimeProvider clock) : ILabLendService
{
    private static RuleException Missing(string message) => new(RuleError.Missing, message);
    private static RuleException Conflict(string message) => new(RuleError.Conflict, message);
    private static RuleException Invalid(string message) => new(RuleError.Invalid, message);
    private static readonly TimeZoneInfo SchoolZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Vienna");
    private static DateOnly SchoolDate(DateTime utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, SchoolZone));
    private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? throw Invalid("Pflichttext darf nicht leer sein.") : value.Trim();
    private static DeviceResponse Map(DeviceAvailability d) => new(d.Id, d.InventoryNumber, d.Name, d.PurchaseDate, d.CategoryId, d.CategoryName, d.IsDefective, d.IsAvailable);
    private static CategoryResponse Map(Category c) => new(c.Id, c.Name, c.MaxLoanDays);
    private static DateTime Utc(DateTime time) => DateTime.SpecifyKind(time, DateTimeKind.Utc);

    public async Task<List<DeviceResponse>> ListDevices(int? categoryId, bool? available, CancellationToken ct) =>
        (await data.ListDevices(categoryId, available, ct)).Select(Map).ToList();
    public async Task<DeviceResponse> GetDevice(int id, CancellationToken ct) => Map(await data.GetDevice(id, ct) ?? throw Missing("Gerät nicht gefunden."));
    public async Task<List<CategoryResponse>> ListCategories(CancellationToken ct) => (await data.ListCategories(ct)).Select(Map).ToList();
    public async Task<CategoryResponse> GetCategory(int id, CancellationToken ct) => Map(await data.GetCategory(id, ct) ?? throw Missing("Kategorie nicht gefunden."));
    public async Task<CategoryResponse> CreateCategory(CategoryRequest request, CancellationToken ct)
    {
        if (request.MaxLoanDays <= 0) throw Invalid("Ausleihdauer muss positiv sein.");
        var category = new Category { Name = Clean(request.Name), MaxLoanDays = request.MaxLoanDays };
        data.AddCategory(category);
        await data.SaveChanges(ct);
        return Map(category);
    }
    private async Task ValidateDevice(DeviceRequest request, CancellationToken ct)
    {
        if (request.PurchaseDate == default || request.PurchaseDate > SchoolDate(clock.GetUtcNow().UtcDateTime)) throw Invalid("Ungültiges Anschaffungsdatum.");
        if (!await data.CategoryExists(request.CategoryId, ct)) throw Missing("Kategorie nicht gefunden.");
    }
    private static void SetDevice(Device device, DeviceRequest request)
    {
        device.InventoryNumber = Clean(request.InventoryNumber).ToUpperInvariant();
        device.Name = Clean(request.Name);
        device.PurchaseDate = request.PurchaseDate;
        device.CategoryId = request.CategoryId;
    }
    public Task<DeviceResponse> CreateDevice(DeviceRequest request, CancellationToken ct) => data.InTransaction(async () =>
    {
        await ValidateDevice(request, ct);
        var device = new Device();
        SetDevice(device, request);
        data.AddDevice(device);
        await data.SaveChanges(ct);
        return await GetDevice(device.Id, ct);
    }, ct);
    public Task UpdateDevice(int id, DeviceRequest request, CancellationToken ct) => data.InTransaction(async () =>
    {
        var device = await data.FindDevice(id, ct) ?? throw Missing("Gerät nicht gefunden.");
        await ValidateDevice(request, ct);
        SetDevice(device, request);
        await data.SaveChanges(ct);
    }, ct);
    public async Task DeleteDevice(int id, CancellationToken ct)
    {
        var device = await data.FindDevice(id, ct) ?? throw Missing("Gerät nicht gefunden.");
        data.DeleteDevice(device);
        await data.SaveChanges(ct); // FK Restrict preserves history.
    }
    private static LoanResponse Map(Loan loan) => new(loan.Id, loan.StudentId, loan.StaffId,
        Utc(loan.LoanedAt), loan.Items.OrderBy(i => i.DeviceId).Select(i => new LoanItemResponse(
            i.DeviceId, i.DueDate, i.ReturnedAt is DateTime t ? Utc(t) : null,
            i.ReturnCondition, i.Remark)).ToList());

    public async Task<LoanResponse> GetLoan(int id, CancellationToken ct)
    {
        return Map(await data.GetLoan(id, ct) ?? throw Missing("Ausleihe nicht gefunden."));
    }
    public Task<LoanResponse> CreateLoan(LoanRequest request, CancellationToken ct)
    {
        if (request.Devices is null || request.Devices.Count == 0 || request.Devices.Any(d => d is null) || request.Devices.Select(d => d.DeviceId).Distinct().Count() != request.Devices.Count)
            throw Invalid("Mindestens ein Gerät; jede ID darf nur einmal vorkommen.");
        return data.InTransaction(async () =>
        {
            var student = await data.GetStudentLoanStatus(request.StudentId, ct) ?? throw Missing("Schüler nicht gefunden.");
            if (!await data.StaffExists(request.StaffId, ct)) throw Missing("Personal nicht gefunden.");
            if (student.IsBlocked) throw Conflict("Schüler hat überfällige Geräte.");
            var ids = request.Devices.Select(d => d.DeviceId).ToArray();
            var devices = await data.GetDevices(ids, ct);
            if (devices.Count != ids.Length) throw Missing("Mindestens ein Gerät wurde nicht gefunden.");
            if (devices.Any(d => !d.IsAvailable)) throw Conflict("Mindestens ein Gerät ist nicht verfügbar.");
            var byId = devices.ToDictionary(d => d.Id);
            var now = clock.GetUtcNow().UtcDateTime;
            var today = SchoolDate(now);
            var items = new List<LoanItem>();
            foreach (var requested in request.Devices.OrderBy(d => d.DeviceId))
            {
                var device = byId[requested.DeviceId];
                var maximum = today.AddDays(Math.Min(device.MaxLoanDays, DateOnly.MaxValue.DayNumber - today.DayNumber));
                var due = requested.DueDate ?? maximum;
                if (due < today) throw Invalid("Fälligkeit vor Ausgabe.");
                if (due > maximum) throw Conflict("Maximale Ausleihdauer überschritten.");
                if (device.NextReservationStartDate is DateOnly next && next <= due)
                    throw Conflict("Ausleihzeitraum überschneidet eine Reservierung.");
                items.Add(new LoanItem { DeviceId = device.Id, DueDate = due });
            }
            var loan = new Loan { StudentId = request.StudentId, StaffId = request.StaffId, LoanedAt = now, Items = items };
            data.AddLoan(loan);
            await data.SaveChanges(ct);
            return Map(loan);
        }, ct);
    }
    public Task ReturnDevice(int loanId, int deviceId, ReturnRequest request, CancellationToken ct)
    {
        if (request.ReturnCondition is not Condition condition || !Enum.IsDefined(condition)) throw Invalid("Ungültiger Rückgabezustand.");
        return data.InTransaction(async () =>
        {
            var item = await data.FindLoanItem(loanId, deviceId, ct) ?? throw Missing("Ausleihposition nicht gefunden.");
            if (item.ReturnedAt.HasValue) throw Conflict("Gerät wurde bereits zurückgegeben.");
            item.ReturnedAt = clock.GetUtcNow().UtcDateTime;
            item.ReturnCondition = condition;
            item.Remark = string.IsNullOrWhiteSpace(request.Remark) ? null : request.Remark.Trim();
            // SQL trigger marks the device defective within this same transaction.
            await data.SaveChanges(ct);
        }, ct);
    }
    public Task Repair(int id, CancellationToken ct) => data.InTransaction(async () =>
    {
        var availability = await data.GetDevice(id, ct) ?? throw Missing("Gerät nicht gefunden.");
        if (!availability.IsDefective || availability.OpenLoanDueDate.HasValue) throw Conflict("Gerät muss defekt und nicht ausgeliehen sein.");
        var device = await data.FindDevice(id, ct) ?? throw Missing("Gerät nicht gefunden.");
        device.IsDefective = false;
        await data.SaveChanges(ct);
    }, ct);
    private static ReservationResponse Map(Reservation r) => new(r.Id, r.TeacherId, r.DeviceId, r.StartDate, r.EndDate, r.Purpose);
    public async Task<List<ReservationResponse>> ListReservations(int? deviceId, CancellationToken ct) =>
        (await data.ListReservations(deviceId, ct)).Select(Map).ToList();
    public async Task<ReservationResponse> GetReservation(int id, CancellationToken ct) =>
        Map(await data.GetReservation(id, ct) ?? throw Missing("Reservierung nicht gefunden."));
    public Task<ReservationResponse> CreateReservation(ReservationRequest request, CancellationToken ct) => data.InTransaction(async () =>
    {
        if (request.StartDate <= SchoolDate(clock.GetUtcNow().UtcDateTime) || request.EndDate < request.StartDate)
            throw Invalid("Reservierung muss in der Zukunft beginnen; Ende darf nicht vor Beginn liegen.");
        if (!await data.TeacherExists(request.TeacherId, ct)) throw Missing("Lehrkraft nicht gefunden.");
        var device = await data.GetDevice(request.DeviceId, ct) ?? throw Missing("Gerät nicht gefunden.");
        if (device.IsDefective) throw Conflict("Defektes Gerät kann nicht reserviert werden.");
        if (await data.HasReservationOverlap(request.DeviceId, request.StartDate, request.EndDate, ct))
            throw Conflict("Reservierungszeiträume überschneiden sich.");
        if (device.OpenLoanDueDate is DateOnly dueDate && dueDate >= request.StartDate)
            throw Conflict("Offene Ausleihe reicht in den Reservierungszeitraum.");
        var reservation = new Reservation { TeacherId = request.TeacherId, DeviceId = request.DeviceId,
            StartDate = request.StartDate, EndDate = request.EndDate,
            Purpose = string.IsNullOrWhiteSpace(request.Purpose) ? null : request.Purpose.Trim() };
        data.AddReservation(reservation);
        await data.SaveChanges(ct);
        return Map(reservation);
    }, ct);
    public async Task<LoanStatisticsResponse> LoanStatistics(DateOnly from, DateOnly to, CancellationToken ct)
    {
        // Both calendar bounds are inclusive; SQL receives a half-open UTC interval.
        if (from == default || to < from || to == DateOnly.MaxValue)
            throw Invalid("Ungültiger Statistikzeitraum.");
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(from.ToDateTime(TimeOnly.MinValue), SchoolZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(to.AddDays(1).ToDateTime(TimeOnly.MinValue), SchoolZone);
        var rows = await data.GetLoanCube(startUtc, endUtc, ct);
        // No aggregation in C#: only select cube levels and map the API contract.
        var devices = rows.Where(x => x.GroupingId == 2)
            .Select(x => new LoanCountResponse(x.DeviceId!.Value, x.DeviceName!, x.LoanCount))
            .ToList();
        var categories = rows.Where(x => x.GroupingId == 1)
            .Select(x => new LoanCountResponse(x.CategoryId!.Value, x.CategoryName!, x.LoanCount))
            .ToList();
        return new(from, to, devices, categories, rows.SingleOrDefault(x => x.GroupingId == 3)?.LoanCount ?? 0L);
    }
    public async Task<List<OverdueResponse>> Overdue(CancellationToken ct) => (await data.Overdue(ct)).Select(i =>
        new OverdueResponse(i.LoanId, i.DeviceId, i.InventoryNumber, i.DeviceName, i.StudentId, i.FirstName, i.LastName, i.SchoolClass, i.Email, i.DueDate)).ToList();
}
