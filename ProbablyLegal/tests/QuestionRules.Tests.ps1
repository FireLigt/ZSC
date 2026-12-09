$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot '../QuestionRules.cs')
function Assert($ok,$label){if(!$ok){throw "FAIL $label"};"PASS $label"}
$q=[ProbablyLegal.QuestionRecord]::new()
Assert ([ProbablyLegal.QuestionRules]::Ask($q,0,$false,$true,$true,0) -eq 0 -and -not $q.admittedKnowledge) 'no fabricated admission for clean goods'
Assert ([ProbablyLegal.QuestionRules]::Ask($q,0,$true,$true,$true,0) -eq -1) 'no retry farming'
Assert ([ProbablyLegal.QuestionRules]::Ask($q,1,$true,$false,$false,0) -eq 1 -and -not $q.recordedAdmission) 'off-camera admission'
Assert ([ProbablyLegal.QuestionRules]::Ask($q,2,$true,$false,$true,0) -eq 2 -and -not $q.recordedAdmission) 'later repeat cannot retroactively record admission'
$q=[ProbablyLegal.QuestionRecord]::new()
Assert ([ProbablyLegal.QuestionRules]::Ask($q,2,$true,$true,$true,36) -eq 1 -and $q.recordedAdmission) 'recorded admission'
