param([string]$OutputName = 'Lulu.exe')
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:$OutputName /win32icon:art\Lulu.ico /resource:art\heads.png,heads.png /resource:art\parts.png,parts.png /resource:art\relay-stride.png,relay-stride.png /resource:art\relay-toward.png,relay-toward.png /resource:art\relay-right.png,relay-right.png /resource:art\relay-lulu.png,relay-lulu.png /resource:art\relay-lulu-more.png,relay-lulu-more.png /resource:art\relay-pair.png,relay-pair.png /resource:art\relay-turn.png,relay-turn.png /resource:art\relay-steps.png,relay-steps.png /reference:"$fx\WPF\WindowsBase.dll" /reference:"$fx\WPF\PresentationFramework.dll" /reference:"$fx\WPF\PresentationCore.dll" /reference:System.Xaml.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll src\Lulu.cs src\Portrait.cs src\Hands.cs src\Scene.cs src\Keyboard.cs src\Relay.cs
if ($LASTEXITCODE -ne 0) {throw "Compilation failed"}
