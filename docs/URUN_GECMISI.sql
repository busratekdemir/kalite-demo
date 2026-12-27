-- Salt okunur örnek. WHERE satırındaki seri numarasını değiştirerek başka bir seti incele.
SELECT w."Code" AS is_emri, u."SerialNumber" AS seri,
       m."Code" AS makine, e."DisplayName" AS personel, s."Name" AS vardiya,
       i."Sequence" AS kontrol,
       i."InspectedAt" AT TIME ZONE 'Europe/Istanbul' AS yerel_zaman,
       coalesce(v."Decision", 'Bekliyor') AS karar,
       (SELECT string_agg(t."Name", ', ' ORDER BY t."Name")
        FROM "ConfirmedDefects" d
        JOIN "DefectTypes" t ON t."Id" = d."DefectTypeId"
        WHERE d."ReviewId" = v."Id") AS kusurlar,
       r."ActionTaken" AS duzeltme
FROM "WorkOrders" w
JOIN "ProductionUnits" u ON u."WorkOrderId" = w."Id"
JOIN "OperationRuns" o ON o."ProductionUnitId" = u."Id"
JOIN "Assignments" a ON a."Id" = o."AssignmentId"
JOIN "Machines" m ON m."Id" = a."MachineId"
JOIN "Employees" e ON e."Id" = a."EmployeeId"
JOIN "Shifts" s ON s."Id" = a."ShiftId"
JOIN "Inspections" i ON i."OperationRunId" = o."Id"
LEFT JOIN "Reviews" v ON v."InspectionId" = i."Id"
LEFT JOIN "Reworks" r ON r."ReviewId" = v."Id"
WHERE u."SerialNumber" = 'SET-0008'
ORDER BY i."InspectedAt", i."Id";
