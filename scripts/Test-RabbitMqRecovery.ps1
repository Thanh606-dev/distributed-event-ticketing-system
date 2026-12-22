param(
    [string]$BaseUrl = "http://localhost:5062",
    [int]$EventId = 1,
    [int]$TimeoutSeconds = 120,
    [switch]$PauseBeforeRecovery
)

$ErrorActionPreference = "Stop"

$runId = [Guid]::NewGuid().ToString("N").Substring(0,8)
$repoRoot = Split-Path $PSScriptRoot -Parent

$ticketBody = @{
    eventId = $EventId
    name = "Recovery Test $runId"
    price = 10000
    totalQuantity = 2
} | ConvertTo-Json

$ticket = Invoke-RestMethod `
    -Uri "$BaseUrl/api/ticket-types" `
    -Method Post `
    -ContentType "application/json" `
    -Body $ticketBody

Write-Host "=== RABBITMQ RECOVERY TEST ===" -ForegroundColor Cyan
Write-Host "Test ticket ID: $($ticket.id)"

Push-Location $repoRoot

try {
    Write-Host "Stopping RabbitMQ..." -ForegroundColor Yellow

    docker compose stop rabbitmq

    if ($LASTEXITCODE -ne 0) {
        throw "Unable to stop RabbitMQ."
    }

    $body = @{
        userId = "test-recovery-$runId"
        ticketTypeId = $ticket.id
        quantity = 1
    } | ConvertTo-Json

    $response = Invoke-WebRequest `
        -Uri "$BaseUrl/api/bookings" `
        -Method Post `
        -ContentType "application/json" `
        -Body $body `
        -UseBasicParsing

    $booking = $response.Content | ConvertFrom-Json
    $bookingId = $booking.id

    if ($response.StatusCode -ne 202 `
        -or $booking.status -ne "Pending") {
        throw "API did not accept booking during broker outage."
    }

    Start-Sleep -Seconds 8

    $pending = Invoke-RestMethod "$BaseUrl/api/bookings/$bookingId"
    $stock = Invoke-RestMethod "$BaseUrl/api/ticket-types/$($ticket.id)"

    Write-Host "HTTP status: $($response.StatusCode)"
    Write-Host "Booking ID: $bookingId"
    Write-Host "Status during outage: $($pending.status)"
    Write-Host "Sold during outage: $($stock.soldQuantity)"

    if ($pending.status -ne "Pending" -or $stock.soldQuantity -ne 0) {
        throw "Unexpected state during outage."
    }

    Write-Host "PASS: Booking preserved during RabbitMQ outage." `
        -ForegroundColor Green

    if ($PauseBeforeRecovery) {
        Read-Host "Press Enter to restart RabbitMQ" | Out-Null
    }
}
finally {
    Write-Host "Restarting RabbitMQ..." -ForegroundColor Yellow

    docker compose up -d rabbitmq

    $restartResult = $LASTEXITCODE
    Pop-Location

    if ($restartResult -ne 0) {
        throw "RabbitMQ restart failed."
    }
}

$deadline = (Get-Date).AddSeconds($TimeoutSeconds)

do {
    Start-Sleep -Seconds 2
    $booking = Invoke-RestMethod "$BaseUrl/api/bookings/$bookingId"
} while ($booking.status -eq "Pending" -and (Get-Date) -lt $deadline)

$after = Invoke-RestMethod "$BaseUrl/api/ticket-types/$($ticket.id)"

Write-Host "Final status: $($booking.status)"
Write-Host "Sold tickets: $($after.soldQuantity)"
Write-Host "Remaining tickets: $($after.remainingQuantity)"
Write-Host "Processed at: $($booking.processedAt)"

if ($booking.status -ne "Confirmed" `
    -or $after.soldQuantity -ne 1 `
    -or $after.remainingQuantity -ne 1 `
    -or -not $booking.processedAt) {
    throw "Recovery test failed."
}

Write-Host "PASS: Booking recovered successfully after RabbitMQ restart." `
    -ForegroundColor Green
