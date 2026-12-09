$ErrorActionPreference='Stop'
Add-Type -Path @((Join-Path $PSScriptRoot '../TransactionEvidence.cs'),(Join-Path $PSScriptRoot '../JudicialServices.cs'))
function Assert($ok,$label){if(!$ok){throw "FAIL $label"};"PASS $label"}
$t=[ProbablyLegal.TradeEvidence]::new();$t.id='t';$t.stolen=$true
Assert ($null -eq [ProbablyLegal.JudicialServices]::Open($t,31)) 'off-camera not automatically charged'
$t.recorded=$true
$c=[ProbablyLegal.JudicialServices]::Open($t,31)
Assert ($c.dueDay -eq 33) 'two-day defense deadline'
Assert ([ProbablyLegal.JudicialServices]::Resolve($c,$t,'W03',$false,$false) -eq -1 -and -not $c.settled) 'irrelevant law rejected'
Assert ([ProbablyLegal.JudicialServices]::Resolve($c,$t,'G02',$false,$false) -eq 0 -and $c.dismissed) 'lack of knowledge proof dismisses'
Assert ([ProbablyLegal.JudicialServices]::Resolve($c,$t,'G02',$false,$false) -eq -1) 'once only'
$t.knownBefore=$true;$c=[ProbablyLegal.JudicialServices]::Open($t,31)
Assert ([ProbablyLegal.JudicialServices]::Resolve($c,$t,'G09',$false,$false) -eq 150 -and -not $c.dismissed) 'procedural rights do not erase proof'
Assert ([ProbablyLegal.JudicialServices]::ProtectionGrant(39,20,2000,21,-1) -eq 0) 'threshold enforced'
Assert ([ProbablyLegal.JudicialServices]::ProtectionGrant(40,20,3000,21,-1) -eq 1000) 'tier one capped'
Assert ([ProbablyLegal.JudicialServices]::ProtectionGrant(100,20,3000,21,-1) -eq 2250) 'tier two'
Assert ([ProbablyLegal.JudicialServices]::ProtectionGrant(100,20,3000,21,20) -eq 0) 'no duplicate theft reimbursement'
Assert ([ProbablyLegal.JudicialServices]::ProtectionGrant(100,20,3000,24,-1) -eq 0) 'expired theft loss'

Assert ([ProbablyLegal.JudicialServices]::VandalismGrant(39,$true,$false) -eq 0) 'vandalism reputation threshold'
Assert ([ProbablyLegal.JudicialServices]::VandalismGrant(40,$true,$false) -eq 300) 'vandalism tier one'
Assert ([ProbablyLegal.JudicialServices]::VandalismGrant(100,$true,$false) -eq 600) 'vandalism tier two'
Assert ([ProbablyLegal.JudicialServices]::VandalismGrant(100,$false,$false) -eq 0) 'no native damage no grant'
Assert ([ProbablyLegal.JudicialServices]::VandalismGrant(100,$true,$true) -eq 0) 'one grant per run'
