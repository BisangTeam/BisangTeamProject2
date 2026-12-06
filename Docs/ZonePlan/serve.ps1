# 구역 평면 도구 서버: index.html을 보여 주고, plans 폴더의 평면 글자 파일을 읽고 쓴다.
#   powershell -NoProfile -ExecutionPolicy Bypass -File Docs/ZonePlan/serve.ps1   → http://localhost:8765/
param([int]$Port = 8765)

$root = $PSScriptRoot
$plans = Join-Path $root 'plans'
New-Item -ItemType Directory -Force $plans | Out-Null
$utf8 = New-Object System.Text.UTF8Encoding $false

function Get-Query([System.Uri]$url, [string]$key) {
  foreach ($pair in $url.Query.TrimStart('?').Split('&')) {
    $kv = $pair.Split('=', 2)
    if ($kv.Count -eq 2 -and $kv[0] -eq $key) { return [System.Uri]::UnescapeDataString($kv[1].Replace('+', ' ')) }
  }
  return $null
}

function Get-PlanPath([string]$name) {
  # 이름에는 글자, 숫자, 빈칸, _ - 만 쓴다 (폴더 밖으로 나가지 못하게).
  if (-not $name -or $name -notmatch '^[\p{L}\p{N}_\- ]{1,60}$') { throw '평면 이름은 글자, 숫자, 빈칸, _ - 만 쓸 수 있어요.' }
  return Join-Path $plans ($name + '.txt')
}

$listener = New-Object System.Net.HttpListener
$listener.Prefixes.Add("http://localhost:$Port/")
$listener.Start()
Write-Host "구역 평면 도구: http://localhost:$Port/  (평면 파일: $plans)"

while ($listener.IsListening) {
  $ctx = $listener.GetContext()
  $req = $ctx.Request
  $res = $ctx.Response
  $status = 200
  $type = 'text/plain; charset=utf-8'
  $body = ''
  try {
    $path = $req.Url.AbsolutePath
    if ($path -eq '/' -or $path -eq '/index.html') {
      $type = 'text/html; charset=utf-8'
      $body = [System.IO.File]::ReadAllText((Join-Path $root 'index.html'), $utf8)
    }
    elseif ($path -eq '/api/list') {
      $type = 'application/json; charset=utf-8'
      $names = Get-ChildItem -Path $plans -Filter '*.txt' | Sort-Object Name | ForEach-Object { '"' + $_.BaseName + '"' }
      $body = '[' + ($names -join ',') + ']'
    }
    elseif ($path -eq '/api/plan') {
      $file = Get-PlanPath (Get-Query $req.Url 'name')
      if ($req.HttpMethod -eq 'POST') {
        $reader = New-Object System.IO.StreamReader($req.InputStream, $utf8)
        $text = $reader.ReadToEnd()
        $reader.Close()
        [System.IO.File]::WriteAllText($file, $text, $utf8)
        $body = 'ok'
      }
      elseif (Test-Path -LiteralPath $file) {
        $body = [System.IO.File]::ReadAllText($file, $utf8)
      }
      else { $status = 404; $body = '평면 파일이 없어요.' }
    }
    else { $status = 404; $body = 'not found' }
  }
  catch { $status = 400; $body = $_.Exception.Message }
  $bytes = $utf8.GetBytes($body)
  $res.StatusCode = $status
  $res.ContentType = $type
  $res.Headers['Cache-Control'] = 'no-store'
  $res.ContentLength64 = $bytes.Length
  try { $res.OutputStream.Write($bytes, 0, $bytes.Length) } catch {}
  $res.Close()
}
