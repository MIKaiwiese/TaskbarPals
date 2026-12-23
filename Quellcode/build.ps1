# Baut TaskbarPals.exe (.NET Framework 4.8, auf Windows 10/11 vorinstalliert)
param([string]$Out = "$PSScriptRoot\..\TaskbarPals.exe", [string]$Define = "RELEASE")
$csc = Get-ChildItem "C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll" | Select-Object -Last 1
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$opts = @("/nologo", "/noconfig", "/nostdlib", "/target:winexe", "/optimize", "/platform:anycpu", "/define:$Define",
          "/win32manifest:$PSScriptRoot\app.manifest", "/out:$Out")
$opts += "mscorlib", "System", "System.Core", "System.Drawing", "System.Windows.Forms" | ForEach-Object { "/r:$fw\$_.dll" }
$opts += "UIAutomationClient", "UIAutomationTypes", "WindowsBase" | ForEach-Object { "/r:$fw\WPF\$_.dll" }
if (Test-Path "$PSScriptRoot\app.ico") { $opts += "/win32icon:$PSScriptRoot\app.ico" }
$opts += "Program.cs", "Menu.cs", "Icons.cs", "Airdrop.cs", "Cryo.cs", "War.cs", "Wild.cs", "Toys.cs", "Family.cs", "Sprites.cs", "Native.cs", "Sounds.cs", "Scene.cs", "Adventure.cs", "AdvView.cs", "AdvForms.cs", "Gear.cs", "Moves.cs", "Battle.cs", "Farm.cs", "Updater.cs" | ForEach-Object { "$PSScriptRoot\$_" }
& dotnet $csc.FullName $opts
exit $LASTEXITCODE
