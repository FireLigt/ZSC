$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot '../GoodsDispute.cs')
function Assert($ok,$label){if(!$ok){throw "FAIL $label"};"PASS $label"}
Assert ([ProbablyLegal.GoodsDispute]::DetectionChance(80,20) -eq 56) 'scavenger heat twenty'
Assert ([ProbablyLegal.GoodsDispute]::DetectionChance(30,20) -eq 21) 'upper skill comparison'
Assert ([ProbablyLegal.GoodsDispute]::DetectionChance(100,100) -eq 100) 'bounded detection'
Assert ([ProbablyLegal.GoodsDispute]::Detect(80,20,55) -and -not [ProbablyLegal.GoodsDispute]::Detect(80,20,56)) 'threshold boundary'
Assert ([ProbablyLegal.GoodsDispute]::Bluff(30,69) -and -not [ProbablyLegal.GoodsDispute]::Bluff(30,70)) 'lower bluff threshold'
Assert (-not [ProbablyLegal.GoodsDispute]::Bluff(95,5) -and [ProbablyLegal.GoodsDispute]::Bluff(95,4)) 'undercover legal knowledge'
