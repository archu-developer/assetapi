$password = 'Pa$$w0rd'
$bytes = [System.Text.Encoding]::UTF8.GetBytes($password)
$hash = [System.Security.Cryptography.SHA256]::Create().ComputeHash($bytes)
$base64 = [Convert]::ToBase64String($hash)
Write-Output $base64
