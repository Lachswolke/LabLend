$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
$dal = 'Backend/LabLend2.DAL'
$api = 'Backend/LabLend2.Api'
function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed: $args" }
}
function Invoke-Ef {
    Invoke-Dotnet ef @args --project $dal --startup-project $api
}
Invoke-Dotnet tool restore
Invoke-Dotnet restore Backend/Backend.slnx
if (-not (Get-ChildItem "$dal/Migrations/*_Initial.cs")) {
    Invoke-Ef migrations add Initial --output-dir Migrations
}
$files = @(Get-ChildItem "$dal/Migrations/*_Initial.cs")
if ($files.Count -ne 1) { throw 'Expected exactly one Initial migration' }
$file = $files[0].FullName
$text = [IO.File]::ReadAllText($file)
if (-not $text.Contains('DatabaseObjects.Up(migrationBuilder)')) {
    $up = [regex]'(\r?\n\s*}\s*\r?\n\s*/// <inheritdoc />\s*\r?\n\s*protected override void Down)'
    $down = [regex]'(protected override void Down\(MigrationBuilder migrationBuilder\)\s*\{)'
    if (-not $up.IsMatch($text) -or -not $down.IsMatch($text)) { throw 'Cannot locate migration methods' }
    $text = $up.Replace($text, "`n            LabLend2.DAL.Data.DatabaseObjects.Up(migrationBuilder);" + '$1',1)
    $text = $down.Replace($text, '$1' + "`n            LabLend2.DAL.Data.DatabaseObjects.Down(migrationBuilder);",1)
    [IO.File]::WriteAllText($file,$text)
}
Invoke-Ef migrations script --output (Join-Path (Get-Location) "initial.sql")
Invoke-Ef database update
