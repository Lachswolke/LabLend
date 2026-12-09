using System.Text.Json.Serialization;
using LabLend2.DAL.Data;
using LabLend2.DAL.Queries;
using LabLend2.DAL.Interfaces;
using LabLend2.BLL.Interfaces;
using LabLend2.BLL.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
var connectionString = builder.Configuration.GetConnectionString("LabLend")
    ?? throw new InvalidOperationException("Set ConnectionStrings__LabLend or configure the Development user secret.");
builder.Services.AddDbContext<LabLendContext>(o => o.UseSqlServer(connectionString));
builder.Services.AddScoped<ILabLendData, LabLendData>();
builder.Services.AddScoped<ILabLendService, LabLendService>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
var app = builder.Build();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    AllowStatusCode404Response = true,
    ExceptionHandler = async context =>
    {
        var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var (status, title) = error switch
        {
            RuleException { Error: RuleError.Invalid } rule => (400, rule.Message),
            RuleException { Error: RuleError.Missing } rule => (404, rule.Message),
            RuleException { Error: RuleError.Conflict } rule => (409, rule.Message),
            DataConflictException conflict => (409, conflict.Message),
            _ => (500, "Interner Serverfehler.")
        };
        await Results.Problem(statusCode: status, title: title).ExecuteAsync(context);
    }
});
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "LabLend v1"));
    app.MapScalarApiReference();
}
app.MapControllers();
app.Run();
