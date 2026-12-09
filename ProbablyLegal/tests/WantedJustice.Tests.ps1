$ErrorActionPreference='Stop'
Add-Type -Path @((Join-Path $PSScriptRoot '../WantedJustice.cs'),(Join-Path $PSScriptRoot '../LegalEngine.cs'))
function Assert($ok,$label){if(!$ok){throw "FAIL $label"};"PASS $label"}
$c=[ProbablyLegal.WantedJustice]::Register('wanted4','id',10,0)
Assert ($c.arrestDay -eq 12 -and $c.identityDispute) 'known identity dispute'
Assert (-not [ProbablyLegal.WantedJustice]::Advance($c,12,$true)) 'no custody while visiting'
Assert ([ProbablyLegal.WantedJustice]::Advance($c,13,$false) -and $c.deadline -eq 16) 'external custody without player'
Assert ([ProbablyLegal.WantedJustice]::Retain($c)) 'retain defense'
Assert ([ProbablyLegal.WantedJustice]::Defend($c,@('G01'),14) -eq -1) 'requires procedurally relevant law'
Assert ([ProbablyLegal.WantedJustice]::Defend($c,@('G09'),14) -eq 200 -and $c.status -eq 'released') 'defense release and fee'
Assert ([ProbablyLegal.WantedJustice]::Defend($c,@('G09'),14) -eq -1) 'no repeat fee'
$c=[ProbablyLegal.WantedJustice]::Register('wanted1','id2',10,0)
$null=[ProbablyLegal.WantedJustice]::Advance($c,12,$false)
Assert ([ProbablyLegal.WantedJustice]::Advance($c,13,$true) -and $c.status -eq 'released') 'native revisit reconciles custody'
Assert ($null -eq [ProbablyLegal.WantedJustice]::Register('serpico7','id3',10,0)) 'special storyline excluded'
$c=[ProbablyLegal.WantedJustice]::Register('wanted7','id4',10,0)
$null=[ProbablyLegal.WantedJustice]::Advance($c,12,$false)
Assert ([ProbablyLegal.WantedJustice]::Advance($c,15,$false) -and $c.status -eq 'closed') 'deadline closes case'
