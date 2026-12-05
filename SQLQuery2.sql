USE ClinicCareDb;
GO

-- ========== جلب المعرّفات بالبريد الإلكتروني ==========
DECLARE @doc1 INT = (SELECT d.Id FROM Doctors d JOIN AspNetUsers u ON u.Id = d.UserId WHERE u.Email = 'doctor1@clinic.com');
DECLARE @doc2 INT = (SELECT d.Id FROM Doctors d JOIN AspNetUsers u ON u.Id = d.UserId WHERE u.Email = 'doctor2@clinic.com');
DECLARE @doc3 INT = (SELECT d.Id FROM Doctors d JOIN AspNetUsers u ON u.Id = d.UserId WHERE u.Email = 'doctor3@clinic.com');

DECLARE @pat1 INT = (SELECT p.Id FROM Patients p JOIN AspNetUsers u ON u.Id = p.UserId WHERE u.Email = 'patient1@clinic.com');
DECLARE @pat2 INT = (SELECT p.Id FROM Patients p JOIN AspNetUsers u ON u.Id = p.UserId WHERE u.Email = 'patient2@clinic.com');
DECLARE @pat3 INT = (SELECT p.Id FROM Patients p JOIN AspNetUsers u ON u.Id = p.UserId WHERE u.Email = 'patient3@clinic.com');

IF @doc1 IS NULL OR @doc2 IS NULL OR @doc3 IS NULL OR @pat1 IS NULL OR @pat2 IS NULL OR @pat3 IS NULL
BEGIN
    RAISERROR(N'شغّل المشروع مرة واحدة أولاً حتى تُنشأ الحسابات التجريبية', 16, 1);
    RETURN;
END

DECLARE @today DATE = CAST(GETDATE() AS DATE);

-- ========== 1) أوقات الدوام: كل الأيام 09:00 - 14:00 ==========
DECLARE @day INT = 0;
WHILE @day <= 6
BEGIN
    INSERT INTO DoctorSchedules (DoctorId, DayOfWeek, StartTime, EndTime)
    SELECT d.Id, @day, CAST('09:00' AS TIME), CAST('14:00' AS TIME)
    FROM Doctors d
    WHERE NOT EXISTS (SELECT 1 FROM DoctorSchedules s
                      WHERE s.DoctorId = d.Id AND s.DayOfWeek = @day);
    SET @day += 1;
END

-- ========== 2) الحجوزات ==========
-- Status: 0 Pending, 1 Confirmed, 2 Cancelled, 3 Completed
-- PaymentStatus: 0 Pending, 1 PaidCash
;WITH src (PatientId, DoctorId, AppointmentDate, AppointmentTime, Status, PaymentStatus) AS
(
    SELECT * FROM (VALUES
        -- بانتظار قبول الاستقبال
        (@pat1, @doc1, DATEADD(DAY,  1, @today), CAST('10:00' AS TIME), 0, 0),
        (@pat3, @doc3, DATEADD(DAY,  1, @today), CAST('09:00' AS TIME), 0, 0),
        -- مؤكدة وجاهزة لكشف الطبيب
        (@pat2, @doc1, DATEADD(DAY,  1, @today), CAST('11:00' AS TIME), 1, 0),
        (@pat3, @doc1, DATEADD(DAY,  2, @today), CAST('09:30' AS TIME), 1, 0),
        -- ملغاة
        (@pat2, @doc2, DATEADD(DAY,  3, @today), CAST('10:00' AS TIME), 2, 0),
        -- مكتملة ومدفوعة (للسجل المرضي)
        (@pat1, @doc1, DATEADD(DAY, -7, @today), CAST('10:00' AS TIME), 3, 1),
        -- مكتملة وبانتظار الدفع (الاستقبال يسجّل الكاش)
        (@pat1, @doc2, DATEADD(DAY, -3, @today), CAST('12:00' AS TIME), 3, 0)
    ) v (PatientId, DoctorId, AppointmentDate, AppointmentTime, Status, PaymentStatus)
)
INSERT INTO Appointments (PatientId, DoctorId, AppointmentDate, AppointmentTime, Status, PaymentStatus)
SELECT s.PatientId, s.DoctorId, s.AppointmentDate, s.AppointmentTime, s.Status, s.PaymentStatus
FROM src s
WHERE NOT EXISTS (SELECT 1 FROM Appointments a
                  WHERE a.PatientId = s.PatientId AND a.DoctorId = s.DoctorId
                    AND a.AppointmentDate = s.AppointmentDate
                    AND a.AppointmentTime = s.AppointmentTime);

-- ========== 3) استمارات الكشف للحجزين المكتملين ==========
INSERT INTO Examinations (AppointmentId, Diagnosis, Prescription, Notes, CreatedAt)
SELECT a.Id,
       N'التهاب في الحلق مع ارتفاع طفيف في الحرارة',
       N'أموكسيسيلين 500 ملغ ثلاث مرات يومياً لمدة 7 أيام',
       N'مراجعة بعد أسبوع إذا استمرت الأعراض',
       DATEADD(DAY, -7, SYSUTCDATETIME())
FROM Appointments a
WHERE a.PatientId = @pat1 AND a.DoctorId = @doc1
  AND a.AppointmentDate = DATEADD(DAY, -7, @today)
  AND a.AppointmentTime = CAST('10:00' AS TIME)
  AND NOT EXISTS (SELECT 1 FROM Examinations e WHERE e.AppointmentId = a.Id);

INSERT INTO Examinations (AppointmentId, Diagnosis, Prescription, Notes, CreatedAt)
SELECT a.Id,
       N'حساسية جلدية خفيفة',
       N'كريم موضعي مرتين يومياً',
N'تجنب العطور ومواد التنظيف القوية',
       DATEADD(DAY, -3, SYSUTCDATETIME())
FROM Appointments a
WHERE a.PatientId = @pat1 AND a.DoctorId = @doc2
  AND a.AppointmentDate = DATEADD(DAY, -3, @today)
  AND a.AppointmentTime = CAST('12:00' AS TIME)
  AND NOT EXISTS (SELECT 1 FROM Examinations e WHERE e.AppointmentId = a.Id);

-- ========== 4) الإشعارات ==========
DECLARE @user1 NVARCHAR(450) = (SELECT UserId FROM Patients WHERE Id = @pat1);
DECLARE @user2 NVARCHAR(450) = (SELECT UserId FROM Patients WHERE Id = @pat2);

INSERT INTO Notifications (UserId, Title, Message, IsRead, CreatedAt)
SELECT n.UserId, n.Title, n.Message, 0, SYSUTCDATETIME()
FROM (VALUES
    (@user1, N'تم الكشف',     N'أضاف د. سارة نتيجة معاينتك، يمكنك مراجعتها مع الطبيب.'),
    (@user1, N'تذكير بموعد',  N'لديك موعد غداً الساعة 10:00 عند د. أحمد.'),
    (@user2, N'تم تأكيد حجزك', N'قبل موظف الاستقبال حجزك غداً الساعة 11:00.')
) n (UserId, Title, Message)
WHERE NOT EXISTS (SELECT 1 FROM Notifications x
                  WHERE x.UserId = n.UserId AND x.Title = n.Title);
GO