# Test district creation endpoint
$headers = @{
    "Content-Type" = "application/json"
}

$body = @{
    name = "Chennai"
} | ConvertTo-Json

try {
    $response = Invoke-RestMethod -Uri "http://localhost:8888/api/organization/districts" -Method Post -Body $body -Headers $headers
    Write-Host "SUCCESS: District created!" -ForegroundColor Green
    Write-Host ($response | ConvertTo-Json -Depth 3)
} catch {
    Write-Host "ERROR: Failed to create district" -ForegroundColor Red
    Write-Host "Status Code: $($_.Exception.Response.StatusCode.value__)"
    Write-Host "Error: $($_.Exception.Message)"
    $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
    $reader.BaseStream.Position = 0
    $reader.DiscardBufferedData()
    Write-Host "Response: $($reader.ReadToEnd())"
}
