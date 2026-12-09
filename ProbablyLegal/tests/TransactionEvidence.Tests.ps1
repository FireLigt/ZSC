$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot '../TransactionEvidence.cs')
function Assert($ok,$label){if(!$ok){throw "FAIL $label"};"PASS $label"}
$c=[ProbablyLegal.JudicialCamera]::new()
Assert ($c.Start() -and $c.battery -eq 80 -and -not $c.Start()) 'start fixed cost, no double start'
Assert ($c.Capture('a','trade1',$true) -and $c.Capture('a','trade2',$true)) 'same visit one clip'
Assert (-not $c.Capture('b','trade3',$true) -and $c.useful) 'full camera still recognizes player offense'
Assert (-not $c.Stop()) 'useful session not fined'
$archive=[Collections.Generic.List[ProbablyLegal.RecordingEvidence]]::new()
Assert ($c.Submit($archive) -eq 1 -and $archive[0].tradeIds.Count -eq 2 -and $archive[0].submitted) 'archive keeps evidence'
Assert ($c.Upgrade() -and $c.capacity -eq 2) 'camera capacity property'
$null=$c.Start()
Assert ($c.Stop() -and -not $c.Stop()) 'empty session penalized once'
$t=[ProbablyLegal.TradeEvidence]::new();$t.stolen=$true
Assert ($t.G02 -eq 'Unknown') 'stolen does not prove knowledge'
$t.knownBefore=$true
Assert ($t.G02 -eq 'Established') 'recorded prior knowledge establishes G02'
$t.stolen=$false
Assert ($t.G02 -eq 'NotEstablished') 'legitimate goods excluded'
$c=[ProbablyLegal.JudicialCamera]::new()
$null=$c.Start()
Assert ($c.CaptureConfirmedCustomer('officer',3,$true)) 'confirmed officer captured'
Assert (-not $c.CanCapture('second')) 'capacity preflight blocks another visit'
$null=$c.Stop()
$archive=[Collections.Generic.List[ProbablyLegal.RecordingEvidence]]::new()
$null=$c.Submit($archive)
$cash=0;$rep=0
Assert ([ProbablyLegal.JudicialRewards]::Claim($archive[0],[ref]$cash,[ref]$rep) -and $cash -eq 2000 -and $rep -eq 20) 'double officer bounty and reputation'
Assert (-not [ProbablyLegal.JudicialRewards]::Claim($archive[0],[ref]$cash,[ref]$rep)) 'no repeated reward'
$clip=[ProbablyLegal.RecordingEvidence]::new();$clip.submitted=$true;$clip.playerOffense=$true
Assert (-not [ProbablyLegal.JudicialRewards]::Claim($clip,[ref]$cash,[ref]$rep)) 'self offense not reward'
$clip.customerConfirmed=$true;$clip.submitted=$false
Assert (-not [ProbablyLegal.JudicialRewards]::Claim($clip,[ref]$cash,[ref]$rep)) 'unsent footage not reward'

$c=[ProbablyLegal.JudicialCamera]::new()
$null=$c.Upgrade()
Assert ($c.Start() -and $c.CaptureConfirmedCustomer('visit1',1,$false) -and $c.CaptureConfirmedCustomer('visit2',2,$false) -and $c.battery -eq 80) 'one activation spans two unique customer visits'
Assert (-not $c.CanCapture('visit3') -and -not $c.Stop()) 'capacity enforced across visits without time drain'

$c=[ProbablyLegal.JudicialCamera]::new()
$null=$c.Start()
$c.RecordSelfOffense('self','trade')
Assert ($c.pending.Count -eq 0 -and $c.useful -and $c.CanCapture('customer')) 'self evidence does not consume customer capacity'
Assert ($c.CaptureConfirmedCustomer('customer',3,$true)) 'customer clip remains available'
$c.RecordSelfOffense('customer','joint')
$null=$c.Stop()
$archive=[Collections.Generic.List[ProbablyLegal.RecordingEvidence]]::new()
$null=$c.Submit($archive)
Assert (-not [ProbablyLegal.JudicialRewards]::Claim($archive[0],[ref]$cash,[ref]$rep)) 'joint offense prevents bounty farming'
$c=[ProbablyLegal.JudicialCamera]::new()
Assert (-not $c.CaptureRelief('lower')) 'no retroactive confession recording'
$null=$c.Start()
Assert ($c.CaptureRelief('lower') -and -not $c.ConfirmRelief('lower')) 'capture first confirm only after stop'
Assert (-not $c.Stop()) 'recorded confession is useful'
Assert (-not $c.ConfirmRelief('other') -and $c.ConfirmRelief('lower') -and -not $c.ConfirmRelief('lower')) 'same dossier confirmation once'
$archive=[Collections.Generic.List[ProbablyLegal.RecordingEvidence]]::new()
$null=$c.Submit($archive)
Assert ([ProbablyLegal.JudicialRewards]::Claim($archive[0],[ref]$cash,[ref]$rep) -and $cash -eq 400 -and $rep -eq 8) 'L04 bounty'
$c=[ProbablyLegal.JudicialCamera]::new();$null=$c.Start();$null=$c.CaptureRelief('lower');$null=$c.Stop()
$archive=[Collections.Generic.List[ProbablyLegal.RecordingEvidence]]::new();$null=$c.Submit($archive)
Assert (-not [ProbablyLegal.JudicialRewards]::Claim($archive[0],[ref]$cash,[ref]$rep) -and $c.pending.Count -eq 0) 'unconfirmed archive no bounty or capacity lock'
Assert ([ProbablyLegal.JudicialRewards]::Bounty(0,$true) -eq 0 -and [ProbablyLegal.JudicialRewards]::Reputation(0,$true) -eq 0) 'tier zero has no payout even for officer'
$c=[ProbablyLegal.JudicialCamera]::new();$null=$c.Start()
Assert (-not $c.CaptureConfirmedCustomer('procedure',0,$true) -and $c.pending.Count -eq 0) 'procedure alone is not a confirmed crime'
$clip=[ProbablyLegal.RecordingEvidence]::new();$clip.submitted=$true;$clip.customerConfirmed=$true;$clip.level=0
Assert (-not [ProbablyLegal.JudicialRewards]::Claim($clip,[ref]$cash,[ref]$rep)) 'legacy zero tier cannot claim'
$c=[ProbablyLegal.JudicialCamera]::new();$null=$c.Start();$c.RecordSelfOffense('before','prior')
Assert ($c.CaptureConfirmedCustomer('before',2,$false) -and $c.pending[0].playerOffense) 'self evidence precedes customer clip without losing linkage'
