$ErrorActionPreference = "Stop"
Add-Type -TypeDefinition (Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot '../Rules.cs'))
function Assert-Rule($ok, $label) {
    if (-not $ok) { throw "FAIL: $label" }
    Write-Output "PASS: $label"
}
$legal = [ProbablyLegal.PumpCase]::new(0)
$null = $legal.Act('inspect')
$null = $legal.Act('buy')
$null = $legal.Act('sell')
$null = $legal.Act('sell')
Assert-Rule ($legal.Credits -eq 295) 'verified purchase and resale only once'
$delay = [ProbablyLegal.PumpCase]::new(1)
$null = $delay.Act('hold')
$null = $delay.Act('buy')
Assert-Rule ($delay.Credits -eq 200) 'custody blocks trade'
$null = $delay.Act('advance')
$r = $delay.Submit($true, @('W04'))
Assert-Rule $delay.Closed 'permit clears charge'
$case = [ProbablyLegal.PumpCase]::new(2)
$null = $case.Act('camera')
$case.Tick(130)
Assert-Rule (-not $case.Recording -and $case.Battery -eq 0 -and $case.Credits -eq 170) 'power loss settles empty session'
$case.Tick(300)
Assert-Rule ($case.Credits -eq 170) 'empty fee charged once'
$case = [ProbablyLegal.PumpCase]::new(2)
foreach ($key in @('inspect','press','camera','press','camera','camera','press','camera')) { $null = $case.Act($key) }
Assert-Rule ($case.Uploaded -and $case.Credits -eq 170) 'off-camera confession can be recorded once and no repeat credit'
$null = $case.Act('camera')
$null = $case.Act('buy')
Assert-Rule $case.Investigated 'player knowingly buys while recording'
$null = $case.Act('sell')
Assert-Rule ($case.Credits -eq 110) 'pending investigation freezes resale'
$null = $case.Submit($false, @('W03','G01','G03'))
$null = $case.Submit($false, @('W03'))
Assert-Rule ($case.Credits -eq 260) 'multi-law report settled once'
$null = $case.Submit($true, @('L05'))
$null = $case.Submit($true, @('L05'))
Assert-Rule ($case.Credits -eq 110) 'player liability settled independently once'
$null = $case.Act('verdict')
$null = $case.Act('sell')
Assert-Rule ($case.Credits -eq 110 -and $case.Seized -and -not $case.Investigated) 'seized property remains blocked after final settlement'
$case = [ProbablyLegal.PumpCase]::new(2)
foreach ($key in @('camera','inspect','camera','verify')) { $null = $case.Act($key) }
Assert-Rule ($case.Credits -eq 200 -and -not $case.Uploaded) 'first recorded false document counts without confession'
$null = $case.Submit($false, @('G03'))
Assert-Rule ($case.Credits -eq 350) 'registry corroborates recorded deceptive offer'
$case = [ProbablyLegal.PumpCase]::new(2)
foreach ($key in @('verify','camera','buy','verdict','verdict')) { $null = $case.Act($key) }
Assert-Rule ($case.Credits -eq -10 -and $case.Seized) 'accepting judgment settles liability once'
$case = [ProbablyLegal.PumpCase]::new(2,$true)
$null = $case.Act('verify')
$null = $case.Submit($false, @('G10'))
Assert-Rule ($case.Credits -eq 200) 'multiplier alone cannot convict'
$null = $case.Submit($false, @('G08'))
Assert-Rule ($case.Credits -eq 500 -and $case.Reputation -eq 8) 'officer double bounty'
