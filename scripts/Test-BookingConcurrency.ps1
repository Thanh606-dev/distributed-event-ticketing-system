param(
    [string]$BaseUrl = "http://localhost:5062",
    [int]$EventId = 1,
    [int]$TimeoutSeconds = 60
)

$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Net.Http

$runId = [Guid]::NewGuid().ToString("N").Substring(0,8)
$userId = "test-concurrency-$runId"

$ticketBody = @{
    eventId = $EventId
    name = "Concurrency Test $runId"
    price = 10000
    totalQuantity = 5
} | ConvertTo-Json

$ticket = Invoke-RestMethod `
    -Uri "$BaseUrl/api/ticket-types" `
    -Method Post `
    -ContentType "application/json" `
    -Body $ticketBody

Write-Host "=== CONCURRENT BOOKING TEST ===" -ForegroundColor Cyan
Write-Host "Test ticket ID: $($ticket.id)"
Write-Host "Available tickets: 5"
Write-Host "Concurrent booking requests: 8"

[Net.ServicePointManager]::DefaultConnectionLimit = 16

$client = [System.Net.Http.HttpClient]::new()
$requests = @()
$bookingIds = @()

try {
    for ($i = 1; $i -le 8; $i++) {
        $body = @{
            userId = $userId
            ticketTypeId = $ticket.id
            quantity = 1
        } | ConvertTo-Json -Compress

        $content = [System.Net.Http.StringContent]::new(
            $body,
            [System.Text.Encoding]::UTF8,
            "application/json")

        $requests += [PSCustomObject]@{
            Content = $content
            Task = $client.PostAsync(
                "$BaseUrl/api/bookings", $content)
        }
    }

    foreach ($request in $requests) {
        $response = $request.Task.GetAwaiter().GetResult()

        try {
            $json = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
            $booking = $json | ConvertFrom-Json

            if ([int]$response.StatusCode -ne 202 `
                -or $booking.status -ne "Pending") {
                throw "Expected HTTP 202 and Pending status."
            }

            $bookingIds += $booking.id
        }
        finally {
            $response.Dispose()
        }
    }
}
finally {
    foreach ($request in $requests) {
        $request.Content.Dispose()
    }

    $client.Dispose()
}

Write-Host "Accepted requests: $($bookingIds.Count)"

$deadline = (Get-Date).AddSeconds($TimeoutSeconds)

do {
    Start-Sleep -Seconds 1

    $history = Invoke-RestMethod `
        "$BaseUrl/api/bookings?userId=$userId"

    $bookings = @($history)

    $unfinished = @($bookings | Where-Object {
        $_.status -notin @("Confirmed", "Rejected")
    }).Count

    $completed = $bookings.Count -eq 8 -and $unfinished -eq 0

} while (-not $completed -and (Get-Date) -lt $deadline)

if (-not $completed) {
    throw "Timed out waiting for all bookings."
}

$confirmed = @($bookings | Where-Object {
    $_.status -eq "Confirmed"
}).Count

$rejected = @($bookings | Where-Object {
    $_.status -eq "Rejected"
}).Count

$after = Invoke-RestMethod "$BaseUrl/api/ticket-types/$($ticket.id)"

$bookings | Sort-Object id |
    Format-Table id, quantity, status, processedAt -AutoSize

Write-Host "Confirmed bookings: $confirmed"
Write-Host "Rejected bookings: $rejected"
Write-Host "Total tickets: $($after.totalQuantity)"
Write-Host "Sold tickets: $($after.soldQuantity)"
Write-Host "Remaining tickets: $($after.remainingQuantity)"

if ($confirmed -ne 5 `
    -or $rejected -ne 3 `
    -or $after.soldQuantity -ne 5 `
    -or $after.remainingQuantity -ne 0) {
    throw "Concurrency test failed."
}

Write-Host "PASS: Concurrent booking completed without overselling." -ForegroundColor Green
