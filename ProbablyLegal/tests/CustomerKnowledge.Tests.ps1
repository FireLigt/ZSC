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

Assert ([ProbablyLegal.CustomerKnowledge]::SupportsBuyer('upperLowerVisitor') -and -not [ProbablyLegal.CustomerKnowledge]::SupportsBuyer('eleanorBailOfficer')) 'ordinary buyer allowlist'
Assert ([ProbablyLegal.CustomerKnowledge]::CounterfeitCategory('CATEGORY_REPLICA') -and -not [ProbablyLegal.CustomerKnowledge]::CounterfeitCategory('CATEGORY_WATER_PURITY')) 'counterfeit category only'
$u.counterfeit=0;$l.counterfeit=100
Assert (-not $u.DetectCounterfeit('visit',11,'CATEGORY_REPLICA') -and $l.DetectCounterfeit('visit',11,'CATEGORY_REPLICA')) 'detection extremes'
$u.counterfeit=50;$r=$u.DetectCounterfeit('visit',11,'CATEGORY_REPLICA')
Assert ($r -eq $u.DetectCounterfeit('visit',11,'CATEGORY_REPLICA')) 'stable repeated inspection'
$u.stolen=0;$l.stolen=100;$l.contraband=100
Assert (-not $u.RecognizesOfferedGoods('v',11,'G02',$true) -and $l.RecognizesOfferedGoods('v',11,'G02',$true)) 'stolen clue respects skill'
Assert ($l.RecognizesOfferedGoods('v',11,'G04',$true) -and -not $l.RecognizesOfferedGoods('v',11,'G04',$false)) 'contraband clue requires actual flag'
Assert (-not $l.RecognizesOfferedGoods('v',11,'G03',$true)) 'no unsupported clue'
