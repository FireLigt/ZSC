$ErrorActionPreference='Stop'
Add-Type -Path @((Join-Path $PSScriptRoot '../LegalEngine.cs'),(Join-Path $PSScriptRoot '../Codex.cs'),(Join-Path $PSScriptRoot '../LawPolicy.cs'),(Join-Path $PSScriptRoot '../TransactionEvidence.cs'),(Join-Path $PSScriptRoot '../LawPractice.cs'),(Join-Path $PSScriptRoot '../LegalIncident.cs'),(Join-Path $PSScriptRoot '../IncidentReview.cs'))
function Assert-Rule($v,$label) { if(!$v){throw "FAIL $label"}; "PASS $label" }
$rules=[ProbablyLegal.LegalEngine]::Rules
Assert-Rule ($rules.Count -eq 54) '54 executable rule definitions'
foreach($a in [ProbablyLegal.Codex]::Articles){
  $r=[ProbablyLegal.LegalEngine]::Find($a.Id)
  if($null -eq $r){throw "Missing $($a.Id)"}
  $f=[ProbablyLegal.FactSet]::new(); $f.AddScope($r.Scope)
  if($r.Evaluate($f) -ne [ProbablyLegal.Verdict]::Unknown){throw "Unknown facts convicted $($a.Id)"}
  foreach($k in $r.Required){$f.Set($k,$true)}
  foreach($k in $r.Exceptions){$f.Set($k,$false)}
  $expected=if($r.Relief){[ProbablyLegal.Verdict]::ReliefEstablished}else{[ProbablyLegal.Verdict]::Established}
  if($r.Evaluate($f) -ne $expected){throw "Elements failed $($a.Id)"}
  if($r.Exceptions.Length){$f.Set($r.Exceptions[0],$true);if($r.Evaluate($f) -ne [ProbablyLegal.Verdict]::NotEstablished){throw "Exception failed $($a.Id)"}}
  $f.Set($r.Required[0],$false)
  if($r.Evaluate($f) -ne [ProbablyLegal.Verdict]::NotEstablished){throw "False element failed $($a.Id)"}
}
Assert-Rule $true 'all 54 positive, unknown, negative and applicable exception paths'
$f=[ProbablyLegal.FactSet]::new();$f.Set('stolen',$true);$f.Set('trade',$false);$f.Set('knowledge',$true)
Assert-Rule ([ProbablyLegal.LegalEngine]::Evaluate('G02',$f) -eq [ProbablyLegal.Verdict]::NotEstablished) 'mere possession not G02'
Assert-Rule ([ProbablyLegal.LegalEngine]::Evaluate('W03',$f) -eq [ProbablyLegal.Verdict]::NotApplicable) 'scope enforcement'



$last=@{}
foreach($a in [ProbablyLegal.Codex]::Articles){
  $p=[ProbablyLegal.LawPolicy]::Find($a.Id)
  if($last.ContainsKey($a.Book) -and $last[$a.Book] -gt $p.Tier){throw "unsorted $($a.Id)"}
  $last[$a.Book]=$p.Tier
  $r=[ProbablyLegal.LegalEngine]::Find($a.Id)
  if(($p.Tier -eq 0) -ne $r.Relief){throw "reward classification $($a.Id)"}
  foreach($v in 0,1,2){$result=$r.Evaluate([ProbablyLegal.LawPractice]::Evidence($a.Id,$v));if($v -eq 0 -and $result -notin @('Established','ReliefEstablished')){throw "practice positive $($a.Id)"};if($v -eq 1 -and $result -ne 'NotEstablished'){throw "practice negative $($a.Id)"};if($v -eq 2 -and $result -ne 'Unknown'){throw "practice unknown $($a.Id)"}}
}
Assert-Rule $true 'all 54 sorted, classified and playable training evidence paths'
$f=[ProbablyLegal.LawPractice]::Evidence('U04',0);$f.Set('deception',$true)
Assert-Rule ([ProbablyLegal.LawPolicy]::IncidentTier($f,[string[]]@('G03','U04','U04')) -eq 2) 'same deception pays highest tier once'
$f=[ProbablyLegal.LawPractice]::Evidence('G08',0);$f.Set('validAuthority',$true)
Assert-Rule ([ProbablyLegal.LegalEngine]::Evaluate('G08',$f) -eq 'Established') 'authorized officer can still abuse authority'
$f=[ProbablyLegal.LawPractice]::Evidence('W02',0);$f.Set('contractGrantsOwnership',$false)
Assert-Rule ([ProbablyLegal.LegalEngine]::Evaluate('W02',$f) -eq 'NotEstablished') 'contract alone does not grant ownership'
$f=[ProbablyLegal.LawPractice]::Evidence('I07',0);$f.Set('lawfulTrade',$false)
Assert-Rule ([ProbablyLegal.LegalEngine]::Evaluate('I07',$f) -eq 'NotEstablished') 'souvenir freedom does not legalize illegal trade'
$f=[ProbablyLegal.LawPractice]::Evidence('L01',0);$f.AddScope('lower');$f.Set('taking',$true);$f.Set('otherOwner',$true);$f.Set('unauthorized',$true)
Assert-Rule ([ProbablyLegal.LegalEngine]::Evaluate('L02',$f) -eq 'NotEstablished') 'abandoned property excluded from L02'

$i=[ProbablyLegal.LegalIncident]::new();$i.id='incident-1';$i.scopes.Add('upper')
foreach($k in 'trade','deception','intent','falseCertification'){$null=$i.Add($k,$true,'recording')}
Assert-Rule ($i.Decide([string[]]@('G03','U04','U04','G10')) -eq 2 -and $i.accepted.Count -eq 2) 'one incident multiple proven charges single highest reward'
Assert-Rule ($i.Decide([string[]]@('G03')) -eq 0 -and -not $i.Add('trade',$false,'late')) 'sealed incident cannot be paid or changed again'
$i=[ProbablyLegal.LegalIncident]::new()
$null=$i.Add('trade',$true,'receipt');$null=$i.Add('stolen',$true,'registry');$null=$i.Add('knowledge',$true,'witness');$null=$i.Add('knowledge',$false,'other-witness')
Assert-Rule ([ProbablyLegal.LegalEngine]::Evaluate('G02',$i.EvaluateFacts()) -eq 'Unknown' -and $i.Decide([string[]]@('G02')) -eq 0 -and -not $i.sealedCase) 'contradictory evidence stays unresolved'
Assert-Rule (-not $i.Add('trade',$false,'receipt')) 'same evidence source cannot rewrite facts'
$i=[ProbablyLegal.LegalIncident]::RecordedRelief('visit')
Assert-Rule ($i.Decide([string[]]@('G01','L04','G10')) -eq 2 -and $i.accepted[0] -eq 'L04') 'relief admission proves only matching charges'
$i=[ProbablyLegal.LegalIncident]::RecordedBribery('visit')
Assert-Rule ($i.officer -and $i.Decide([string[]]@('G06','G08','G10')) -eq 3 -and $i.accepted.Count -eq 1) 'bribery incident does not fabricate other charges'

$c=[ProbablyLegal.JudicialCamera]::new()
$null=$c.Start()
$i=[ProbablyLegal.LegalIncident]::RecordedRelief('a')
$j=[ProbablyLegal.LegalIncident]::RecordedBribery('a')
$k=[ProbablyLegal.LegalIncident]::RecordedRelief('b')
$null=$c.Capture('a',$i.id,$false)
$null=$c.Capture('a',$j.id,$false)
$clip=$c.pending[0]
$inc=[ProbablyLegal.LegalIncident[]]@($i,$j,$k)
Assert-Rule (-not $clip.customerConfirmed) 'capture does not convict'
Assert-Rule ([ProbablyLegal.IncidentReview]::Confirm($clip,$inc,[string[]]@('G01')) -eq 0 -and -not $clip.customerConfirmed) 'incorrect citation cannot convict'
$null=$c.Stop()
Assert-Rule ([ProbablyLegal.IncidentReview]::Confirm($clip,$inc,[string[]]@('L04','G06','G06')) -eq 2 -and $clip.level -eq 3 -and $clip.officer -and -not $k.sealedCase) 'multi-charge review isolates dossier and highest reward'
Assert-Rule ([ProbablyLegal.IncidentReview]::Confirm($clip,$inc,[string[]]@('L04','G06')) -eq 0) 'repeat review no duplicate conviction'
Assert-Rule ([ProbablyLegal.IncidentReview]::Evaluate('a','L04',$inc,[ProbablyLegal.Verdict]::Unknown) -eq 'Established') 'display uses actual recorded facts'
$archive=[Collections.Generic.List[ProbablyLegal.RecordingEvidence]]::new()
$null=$c.Upgrade();$null=$c.Start();$null=$c.Capture('b',$k.id,$false);$null=$c.Stop()
Assert-Rule ($c.Submit($archive,'a') -eq 1 -and $c.pending.Count -eq 1 -and $c.pending[0].dossier -eq 'b') 'targeted filing preserves other customers'
Assert-Rule ([ProbablyLegal.IncidentReview]::Confirm($archive[0],$inc,[string[]]@('L04')) -eq 0) 'archived footage cannot be re-reviewed'
