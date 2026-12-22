param(
    [string]$BaseUrl = "http://localhost:5062",
    [int]$TicketTypeId = 1,
    [int]$TimeoutSeconds = 30
)

$ErrorActionPreference = "Stop"
$BaseUrl = $BaseUrl.TrimEnd('/')

$before = Invoke-RestMethod "$BaseUrl/api/ticket-types/$TicketTypeId"

if ($before.totalQuantity -ge [int]::MaxValue) {
    throw "Ticket quantity exceeds test limits."
}

$quantity = [int]($before.totalQuantity + 1)
$userId = "test-rejected-$([Guid]::NewGuid().ToString('N').Substring(0,8))"

$body = @{
    userId = $userId
    ticketTypeId = $TicketTypeId
    quantity = $quantity
} | ConvertTo-Json

Write-Host "=== BOOKING REJECTION TEST ===" -ForegroundColor Cyan
Write-Host "Remaining tickets: $($before.remainingQuantity)"
Write-Host "Requested quantity: $quantity"

$response = Invoke-WebRequest `
    -Uri "$BaseUrl/api/bookings" `
    -Method Post `
    -ContentType "application/json" `
    -Body $body `
    -UseBasicParsing

$booking = $response.Content | ConvertFrom-Json

if ($response.StatusCode -ne 202 -or $booking.status -ne "Pending") {
    throw "Expected HTTP 202 and Pending status."
}

Write-Host "HTTP status: $($response.StatusCode)"
Write-Host "Booking ID: $($booking.id)"
Write-Host "Initial status: $($booking.status)"

$bookingId = $booking.id
$deadline = (Get-Date).AddSeconds($TimeoutSeconds)

do {
    Start-Sleep -Milliseconds 500
    $booking = Invoke-RestMethod "$BaseUrl/api/bookings/$bookingId"
} while ($booking.status -eq "Pending" -and (Get-Date) -lt $deadline)

$after = Invoke-RestMethod "$BaseUrl/api/ticket-types/$TicketTypeId"

Write-Host "Final status: $($booking.status)"
Write-Host "Rejection reason: $($booking.rejectionReason)"
Write-Host "Processed at: $($booking.processedAt)"
Write-Host "Sold before: $($before.soldQuantity)"
Write-Host "Sold after: $($after.soldQuantity)"
Write-Host "Remaining before: $($before.remainingQuantity)"
Write-Host "Remaining after: $($after.remainingQuantity)"

if ($booking.status -ne "Rejected" `
    -or [string]::IsNullOrWhiteSpace($booking.rejectionReason) `
    -or -not $booking.processedAt) {
    throw "Booking rejection test failed."
}

if ($before.soldQuantity -ne $after.soldQuantity `
    -or $before.remainingQuantity -ne $after.remainingQuantity) {
    throw "Ticket inventory changed unexpectedly."
}

Write-Host "PASS: Booking rejected and inventory preserved." -ForegroundColor Green
