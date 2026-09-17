-- ============================================================================
-- Script de Datos de Prueba: Sistema de Vouchers
-- ============================================================================
-- Descripción: Inserta datos de prueba para el módulo de vouchers
-- IMPORTANTE: Solo para desarrollo/testing, NO ejecutar en producción
-- ============================================================================

-- Insertar reportes de prueba
INSERT INTO voucher_reports (
    "UserId", 
    "ClientId", 
    "ClientName", 
    "Month", 
    "Year", 
    "Status", 
    "CreatedAt"
) VALUES 
-- Reporte 1: Pendiente (recién creado)
(
    1, -- UserId (asume que existe usuario con Id=1)
    NULL, -- Sin cliente
    NULL,
    3, -- Marzo
    2026,
    'Pending',
    CURRENT_TIMESTAMP
),
-- Reporte 2: Procesando (en curso)
(
    1,
    125, -- ClientId (ajusta según tu DB)
    'Cliente Test S.A.',
    3, -- Marzo
    2026,
    'Processing',
    CURRENT_TIMESTAMP - INTERVAL '10 minutes'
),
-- Reporte 3: Completado exitosamente
(
    1,
    125,
    'Cliente Test S.A.',
    2, -- Febrero
    2026,
    'Completed',
    CURRENT_TIMESTAMP - INTERVAL '2 days'
)
RETURNING "Id", "Status", "Month", "Year";

-- Obtener IDs de los reportes creados
DO $$
DECLARE
    report_id_1 INTEGER;
    report_id_2 INTEGER;
    report_id_3 INTEGER;
BEGIN
    -- Obtener IDs de los últimos 3 reportes insertados
    SELECT "Id" INTO report_id_1 
    FROM voucher_reports 
    ORDER BY "Id" DESC 
    OFFSET 2 LIMIT 1;
    
    SELECT "Id" INTO report_id_2 
    FROM voucher_reports 
    ORDER BY "Id" DESC 
    OFFSET 1 LIMIT 1;
    
    SELECT "Id" INTO report_id_3 
    FROM voucher_reports 
    ORDER BY "Id" DESC 
    LIMIT 1;
    
    -- Actualizar reporte 3 con ExcelUrl y ProcessedAt
    UPDATE voucher_reports 
    SET 
        "ExcelUrl" = '/uploads/vouchers/comprobantes_' || report_id_3 || '_' || EXTRACT(EPOCH FROM NOW())::BIGINT || '.xlsx',
        "ProcessedAt" = CURRENT_TIMESTAMP - INTERVAL '2 days'
    WHERE "Id" = report_id_3;
    
    -- Insertar imágenes para reporte 1 (Pending)
    INSERT INTO voucher_images (
        "ReportId",
        "FileName",
        "ImagePath",
        "ImageUrl",
        "FileSize",
        "MimeType"
    ) VALUES
    (
        report_id_1,
        'ticket_cfdi.png',
        'uploads/vouchers/' || report_id_1 || '/ticket_cfdi.png',
        '/uploads/vouchers/' || report_id_1 || '/ticket_cfdi.png',
        52148, -- ~52KB
        'image/png'
    ),
    (
        report_id_1,
        'ticket_2.png',
        'uploads/vouchers/' || report_id_1 || '/ticket_2.png',
        '/uploads/vouchers/' || report_id_1 || '/ticket_2.png',
        48920, -- ~49KB
        'image/png'
    );
    
    -- Insertar imágenes para reporte 2 (Processing)
    INSERT INTO voucher_images (
        "ReportId",
        "FileName",
        "ImagePath",
        "ImageUrl",
        "FileSize",
        "MimeType"
    ) VALUES
    (
        report_id_2,
        'factura_001.jpg',
        'uploads/vouchers/' || report_id_2 || '/factura_001.jpg',
        '/uploads/vouchers/' || report_id_2 || '/factura_001.jpg',
        156789,
        'image/jpeg'
    );
    
    -- Insertar imágenes para reporte 3 (Completed)
    INSERT INTO voucher_images (
        "ReportId",
        "FileName",
        "ImagePath",
        "ImageUrl",
        "FileSize",
        "MimeType"
    ) VALUES
    (
        report_id_3,
        'comprobante_visa.pdf',
        'uploads/vouchers/' || report_id_3 || '/comprobante_visa.pdf',
        '/uploads/vouchers/' || report_id_3 || '/comprobante_visa.pdf',
        245680,
        'application/pdf'
    ),
    (
        report_id_3,
        'voucher_mastercard.jpg',
        'uploads/vouchers/' || report_id_3 || '/voucher_mastercard.jpg',
        '/uploads/vouchers/' || report_id_3 || '/voucher_mastercard.jpg',
        198456,
        'image/jpeg'
    ),
    (
        report_id_3,
        'ticket_amex.png',
        'uploads/vouchers/' || report_id_3 || '/ticket_amex.png',
        '/uploads/vouchers/' || report_id_3 || '/ticket_amex.png',
        87654,
        'image/png'
    );
    
    RAISE NOTICE '════════════════════════════════════════════════════════';
    RAISE NOTICE 'Datos de prueba insertados exitosamente';
    RAISE NOTICE '════════════════════════════════════════════════════════';
    RAISE NOTICE 'Reporte 1 (Pending): ID %, 2 imágenes', report_id_1;
    RAISE NOTICE 'Reporte 2 (Processing): ID %, 1 imagen', report_id_2;
    RAISE NOTICE 'Reporte 3 (Completed): ID %, 3 imágenes', report_id_3;
    RAISE NOTICE '════════════════════════════════════════════════════════';
END $$;

-- Mostrar resumen de datos insertados
SELECT 
    vr."Id" as "ReportId",
    vr."Status",
    vr."Month" || '/' || vr."Year" as "Period",
    vr."ClientName",
    COUNT(vi."Id") as "NumImages",
    vr."ExcelUrl"
FROM voucher_reports vr
LEFT JOIN voucher_images vi ON vi."ReportId" = vr."Id"
WHERE vr."CreatedAt" > CURRENT_TIMESTAMP - INTERVAL '1 hour'
GROUP BY vr."Id", vr."Status", vr."Month", vr."Year", vr."ClientName", vr."ExcelUrl"
ORDER BY vr."Id" DESC;
