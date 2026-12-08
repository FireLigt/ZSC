$ErrorActionPreference='Stop'
Add-Type -Path @((Join-Path $PSScriptRoot '../LegalEngine.cs'),(Join-Path $PSScriptRoot '../Codex.cs'))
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
