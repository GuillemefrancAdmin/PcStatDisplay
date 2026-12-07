param([string]$Path = 'C:\ProgramData\PcStatDisplay\service.log')
$lines = Get-Content $Path
$ev = New-Object System.Collections.ArrayList
foreach ($l in $lines) {
    if ($l -notmatch '^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})') { continue }
    $t = [datetime]::ParseExact($Matches[1], 'yyyy-MM-dd HH:mm:ss', $null)
    $kind = ''
    if ($l -match 'Sensor service starting') { $kind = 'START' }
    elseif ($l -match 'Sensor service stopping') { $kind = 'STOP' }
    elseif ($l -match 'Publishing snapshots') { $kind = 'PIPE' }
    else { continue }
    [void]$ev.Add([pscustomobject]@{ T = $t; K = $kind })
}
$sorted = $ev | Sort-Object T
$live = 0; $max = 0; $overlap = 0; $marks = New-Object System.Collections.ArrayList
foreach ($e in $sorted) {
    if ($e.K -eq 'START') {
        $live++
        if ($live -gt 1) {
            $overlap++
            [void]$marks.Add(("{0}  instance #{1} started while {2} already live" -f $e.T.ToString('MM-dd HH:mm:ss'), $live, ($live-1)))
        }
        if ($live -gt $max) { $max = $live }
    }
    elseif ($e.K -eq 'STOP') { $live--; if ($live -lt 0) { $live = 0 } }
}
"max concurrent service instances in the log : $max"
"starts that overlapped a live instance      : $overlap"
''
'--- overlap moments (first 30) ---'
$marks | Select-Object -First 30
