# Yanit suresi olcumu.
#
# Ayni derlemeyi Caching__PublicListsSeconds=0 ve =30 ile calistirip bu
# betigi iki kez kosarak onbellegin kazancini olcer. Sonuclar
# docs/PERFORMANCE.md icinde kayitlidir.
#
#   pwsh ./scripts/bench.ps1 -BaseUrl http://localhost:5390 -N 60

param([string]$BaseUrl = "http://localhost:5390", [int]$N = 60)

$paths = @("/api/Post?page=1&pageSize=9", "/api/Post/popular/5", "/api/Post/latest/5", "/api/Post/featured")

foreach ($path in $paths) {
    $url = "$BaseUrl$path"
    # Isinma: JIT ve ilk baglanti maliyeti olcume karismasin.
    for ($i = 0; $i -lt 5; $i++) { try { Invoke-WebRequest -Uri $url -UseBasicParsing | Out-Null } catch {} }

    $samples = New-Object System.Collections.Generic.List[double]
    for ($i = 0; $i -lt $N; $i++) {
        $sw = [System.Diagnostics.Stopwatch]::StartNew()
        try { Invoke-WebRequest -Uri $url -UseBasicParsing | Out-Null } catch {}
        $sw.Stop()
        $samples.Add($sw.Elapsed.TotalMilliseconds)
    }

    $sorted = $samples | Sort-Object
    $median = $sorted[[int]($sorted.Count / 2)]
    $p95 = $sorted[[int]($sorted.Count * 0.95)]
    $mean = ($samples | Measure-Object -Average).Average

    "{0,-34} ortanca {1,7:N2} ms   ortalama {2,7:N2} ms   p95 {3,7:N2} ms" -f $path, $median, $mean, $p95
}
