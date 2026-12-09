$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot '../CustomerKnowledge.cs')
function Assert($ok,$label){if(!$ok){throw "FAIL $label"};"PASS $label"}
$u=[ProbablyLegal.CustomerKnowledge]::Create('upper',0,0,0,0)
$l=[ProbablyLegal.CustomerKnowledge]::Create('lower',0,0,0,0)
Assert ($u.law -gt $l.law -and $u.KnowsLaw -and -not $l.KnowsLaw) 'upper legal familiarity'
Assert ($l.stolen -gt $u.stolen -and $l.contraband -gt $u.contraband -and $l.counterfeit -gt $u.counterfeit) 'lower goods familiarity'
Assert ($l.Recognizes('G03',50) -and -not $u.Recognizes('G03',50)) 'counterfeit expertise'
Assert ($l.Recognizes('G02',50) -and -not $u.Recognizes('G02',50)) 'stolen expertise'
Assert ($l.Recognizes('G04',50) -and -not $u.Recognizes('G04',50)) 'contraband expertise'
Assert ([ProbablyLegal.CustomerKnowledge]::Create('security',20,20,20,20).law -eq 100) 'bounded scores'
