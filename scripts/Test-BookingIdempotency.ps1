param(
    [int]$BookingId = 1,
    [string]$BaseUrl = "http://localhost:5062",
    [int]$TimeoutSeconds = 45
)

$ErrorActionPreference = "Stop"

$settings = Get-Content (Join-Path $PSScriptRoot "..\.env") -Raw |
    ConvertFrom-StringData

$credentials = "$($settings['RABBITMQ_USER']):$($settings['RABBITMQ_PASSWORD'])"

$encoded = [Convert]::ToBase64String(
    [Text.Encoding]::UTF8.GetBytes($credentials))

$headers = @{ Authorization = "Basic $encoded" }

$queueUrl = "http://localhost:15672/api/queues/%2F/booking.requests"
$publishUrl = "http://localhost:15672/api/exchanges/%2F/amq.default/publish"

$bookingBefore = Invoke-RestMethod "$BaseUrl/api/bookings/$BookingId"

if ($bookingBefore.status -ne "Confirmed") {
    throw "Select an already confirmed booking."
}

$ticketUrl = "$BaseUrl/api/ticket-types/$($bookingBefore.ticketTypeId)"
$before = Invoke-RestMethod $ticketUrl

$queueBefore = Invoke-RestMethod $queueUrl -Headers $headers

if ($queueBefore.consumers -lt 1 -or $queueBefore.messages -ne 0) {
    throw "Worker must be connected and queue must be empty."
}

$ackBefore = [long]$queueBefore.message_stats.ack

$messageId = [Guid]::NewGuid().ToString()

$payload = @{
    MessageId = $messageId
    BookingId = $BookingId
    RequestedAt = [DateTimeOffset]::UtcNow.ToString("O")
} | ConvertTo-Json -Compress

$body = @{
    properties = @{
        delivery_mode = 2
        content_type = "application/json"
        message_id = $messageId
    }
    routing_key = "booking.requests"
    payload = $payload
    payload_encoding = "string"
} | ConvertTo-Json -Depth 5

Write-Host "=== BOOKING IDEMPOTENCY TEST ===" -ForegroundColor Cyan
Write-Host "Booking ID: $BookingId"
Write-Host "Message ID: $messageId"

for ($i = 1; $i -le 2; $i++) {
    $result = Invoke-RestMethod `
        -Uri $publishUrl `
        -Method Post `
        -Headers $headers `
        -ContentType "application/json" `
        -Body $body

    if (-not $result.routed) {
        throw "Message could not be routed."
    }

    Write-Host "Duplicate message $i published."
}

$deadline = (Get-Date).AddSeconds($TimeoutSeconds)

do {
    Start-Sleep -Seconds 2
    $queue = Invoke-RestMethod $queueUrl -Headers $headers
    $ackAfter = [long]$queue.message_stats.ack

    $completed = ($ackAfter -ge ($ackBefore + 2)) `
        -and ($queue.messages -eq 0)

} while (-not $completed -and (Get-Date) -lt $deadline)

if (-not $completed) {
    throw "Timed out waiting for duplicate message acknowledgements."
}

$after = Invoke-RestMethod $ticketUrl
$bookingAfter = Invoke-RestMethod "$BaseUrl/api/bookings/$BookingId"

Write-Host "Acknowledged messages: $($ackAfter - $ackBefore)"
Write-Host "Booking status: $($bookingAfter.status)"
Write-Host "Sold before: $($before.soldQuantity)"
Write-Host "Sold after: $($after.soldQuantity)"
Write-Host "Remaining before: $($before.remainingQuantity)"
Write-Host "Remaining after: $($after.remainingQuantity)"

if ($bookingAfter.status -ne "Confirmed" `
    -or $bookingAfter.processedAt -ne $bookingBefore.processedAt `
    -or $before.soldQuantity -ne $after.soldQuantity `
    -or $before.remainingQuantity -ne $after.remainingQuantity) {
    throw "Duplicate processing changed booking or inventory."
}

Write-Host "PASS: Duplicate messages did not change inventory." -ForegroundColor Green
