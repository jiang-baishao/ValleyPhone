$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\..\BankBook.cs","$PSScriptRoot\BankScenarios.cs"
[ValleyPhone.BankScenarios]::Run()
