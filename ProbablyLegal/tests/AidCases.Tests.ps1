$ErrorActionPreference='Stop'
Add-Type -Path @((Join-Path $PSScriptRoot '../AidCases.cs'),(Join-Path $PSScriptRoot '../LegalEngine.cs'))
function Assert($ok,$label){if(!$ok){throw "FAIL $label"};"PASS $label"}
$c=[ProbablyLegal.AidRules]::Open('d','wanted4',$true,4)
Assert ($c.kind -eq 'identity' -and $c.hearingDay -eq 6) 'identity aid and deadline'
$seen=@();1..3|%{$seen += [ProbablyLegal.AidRules]::Prompt($c,0)}
Assert (($seen|Sort-Object -Unique).Count -eq 3) 'no duplicate prompt per cycle'
Assert (-not [ProbablyLegal.AidRules]::Cite($c,'invalid')) 'unknown law rejected'
$null=[ProbablyLegal.AidRules]::Cite($c,'G09');$null=[ProbablyLegal.AidRules]::Cite($c,'G09')
Assert ($c.cited.Count -eq 1) 'duplicate law deduped'
$c.testimony.Add('identity-dispute');$null=[ProbablyLegal.AidRules]::Review($c)
Assert ($c.status -eq 'reviewed' -and -not $c.nativeArrestObserved) 'review does not alter native custody'
$c=[ProbablyLegal.AidRules]::Open('d2','serpico7',$true,4)
Assert ($c.kind -eq 'serpico') 'special story recognized'
Assert (-not [ProbablyLegal.AidRules]::Bluff($c,'G09',0)) 'no bluff without low knowledge'
$c.knowledgeLow=$true
Assert ([ProbablyLegal.AidRules]::Bluff($c,'G09',20) -and $c.hearingDay -eq 7) 'one day delay success'
Assert (-not [ProbablyLegal.AidRules]::Bluff($c,'G09',0)) 'bluff one attempt'
Assert ([ProbablyLegal.AidRules]::Kind('eleanorBailOfficer',$false) -eq 'eleanor') 'bail stage recognized'
Assert (-not [ProbablyLegal.AidRules]::Expire($c,6) -and [ProbablyLegal.AidRules]::Expire($c,7)) 'bluff changes actual deadline'
