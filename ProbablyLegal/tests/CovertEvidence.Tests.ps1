$ErrorActionPreference='Stop'
Add-Type -Path @((Join-Path $PSScriptRoot '../CovertEvidence.cs'),(Join-Path $PSScriptRoot '../TransactionEvidence.cs'),(Join-Path $PSScriptRoot '../JudicialServices.cs'))
function Assert($ok,$label){if(!$ok){throw "FAIL $label"};"PASS $label"}
Assert ([ProbablyLegal.CovertEvidence]::Assign('resident',$true,0) -eq 2) 'undercover branch'
Assert ([ProbablyLegal.CovertEvidence]::Assign('resident',$true,10) -eq 1) 'civilian branch'
Assert ([ProbablyLegal.CovertEvidence]::Assign('resident',$false,0) -eq 0) 'excluded characters'
Assert ([ProbablyLegal.CovertEvidence]::Assign('resident',$true,15) -eq 0) 'probability boundary'
Assert ([ProbablyLegal.CovertEvidence]::Prompt(0) -eq '' -and [ProbablyLegal.CovertEvidence]::Prompt(2).Length -gt 0) 'visible suspicious cue'
Assert (-not [ProbablyLegal.CovertEvidence]::Records(2,$false,$true,$true)) 'no transaction no evidence'
Assert (-not [ProbablyLegal.CovertEvidence]::Records(2,$true,$true,$false)) 'unknown intent no evidence'
Assert (-not [ProbablyLegal.CovertEvidence]::Records(2,$true,$false,$true)) 'clean goods no evidence'
$t=[ProbablyLegal.TradeEvidence]::new();$t.id='t';$t.stolen=$true;$t.knownBefore=$true;$t.covertRecorded=[ProbablyLegal.CovertEvidence]::Records(1,$true,$true,$true)
$c=[ProbablyLegal.JudicialServices]::Open($t,5)
Assert ($c.filedDay -eq 6 -and $c.dueDay -eq 8) 'delayed hidden evidence'
Assert ([ProbablyLegal.JudicialServices]::Resolve($c,$t,'G09',$false,$false) -eq 150) 'hidden footage proof'
Assert ([ProbablyLegal.CovertEvidence]::Assign('lower',$true,0) -eq 2) 'undercover ordinary lower buyer'
Assert ([ProbablyLegal.CovertEvidence]::CounterEvidence(2,$false,$true,$true)) 'recorded officer solicitation'
Assert (-not [ProbablyLegal.CovertEvidence]::CounterEvidence(2,$false,$false,$true)) 'no retroactive recording'
Assert (-not [ProbablyLegal.CovertEvidence]::CounterEvidence(2,$true,$true,$true)) 'one counter opportunity'
Assert (-not [ProbablyLegal.CovertEvidence]::CounterEvidence(1,$false,$true,$true)) 'civilian inquiry not bribery'
