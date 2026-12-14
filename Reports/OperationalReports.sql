-- Telecom Service Orders
-- Operational Reporting Queries


-- Report 1: Total orders by status

SELECT
    "Status",
    COUNT(*) AS "TotalOrders"
FROM "ServiceOrders"
GROUP BY "Status"
ORDER BY "TotalOrders" DESC;


-- Report 2: Completed installations per technician

SELECT
    t."Id" AS "TechnicianId",
    t."FirstName",
    t."LastName",
    COUNT(a."Id") AS "CompletedInstallations"
FROM "Technicians" t
LEFT JOIN "Appointments" a
    ON t."Id" = a."TechnicianId"
    AND a."IsCompleted" = TRUE
    AND a."IsCancelled" = FALSE
GROUP BY
    t."Id",
    t."FirstName",
    t."LastName"
ORDER BY "CompletedInstallations" DESC;


-- Report 3: Average time from order creation to activation

SELECT
    ROUND(
        AVG(
            EXTRACT(EPOCH FROM
                (h."ChangedAt" - o."CreatedAt")
            ) / 60
        )::numeric,
        2
    ) AS "AverageActivationMinutes"
FROM "ServiceOrders" o
JOIN "OrderStatusHistories" h
    ON o."Id" = h."ServiceOrderId"
WHERE h."NewStatus" = 'Active';


-- Report 4: Total cancelled orders

SELECT
    COUNT(*) AS "TotalCancelledOrders"
FROM "ServiceOrders"
WHERE "Status" = 'Cancelled';


-- Report 5: Upcoming installations

SELECT
    a."Id" AS "AppointmentId",
    o."Id" AS "ServiceOrderId",
    c."FirstName" AS "CustomerFirstName",
    c."LastName" AS "CustomerLastName",
    t."FirstName" AS "TechnicianFirstName",
    t."LastName" AS "TechnicianLastName",
    a."StartTime",
    a."EndTime",
    o."InternetPlan"
FROM "Appointments" a
JOIN "ServiceOrders" o
    ON a."ServiceOrderId" = o."Id"
JOIN "Customers" c
    ON o."CustomerId" = c."Id"
JOIN "Technicians" t
    ON a."TechnicianId" = t."Id"
WHERE a."StartTime" > CURRENT_TIMESTAMP
    AND a."IsCompleted" = FALSE
    AND a."IsCancelled" = FALSE
ORDER BY a."StartTime";


-- Report 6: Customers with multiple service orders

SELECT
    c."Id" AS "CustomerId",
    c."FirstName",
    c."LastName",
    COUNT(o."Id") AS "TotalOrders"
FROM "Customers" c
JOIN "ServiceOrders" o
    ON c."Id" = o."CustomerId"
GROUP BY
    c."Id",
    c."FirstName",
    c."LastName"
HAVING COUNT(o."Id") > 1
ORDER BY "TotalOrders" DESC;