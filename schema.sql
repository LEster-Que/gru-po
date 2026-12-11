-- =====================================================================
--  Clinic Appointment and Patient Management System  (Gru-Po)
--  MySQL 8.0+ schema + sample data
--
--  Run it once:   mysql -u root -p < Database/schema.sql
--  (Re-running DROPS and recreates the tables, so it also works as a reset.)
-- =====================================================================

CREATE DATABASE IF NOT EXISTS gru_po_clinic
    CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE gru_po_clinic;

SET FOREIGN_KEY_CHECKS = 0;
DROP TABLE IF EXISTS consultations;
DROP TABLE IF EXISTS appointments;
DROP TABLE IF EXISTS doctor_availability;
DROP TABLE IF EXISTS users;
DROP TABLE IF EXISTS admins;
DROP TABLE IF EXISTS doctors;
DROP TABLE IF EXISTS patients;
SET FOREIGN_KEY_CHECKS = 1;

-- ---------------------------------------------------------------------
-- 1. patients
-- ---------------------------------------------------------------------
CREATE TABLE patients (
    patient_id     INT  NOT NULL AUTO_INCREMENT,
    full_name      VARCHAR(100)  NOT NULL,
    date_of_birth  DATE          NOT NULL,
    gender         ENUM('Female','Male','Other') NOT NULL,
    phone          VARCHAR(30)   NOT NULL,
    address        VARCHAR(255)  NULL,
    notes          TEXT          NULL,
    created_at     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (patient_id),
    KEY idx_patients_name (full_name)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 2. doctors
-- ---------------------------------------------------------------------
CREATE TABLE doctors (
    doctor_id       INT  NOT NULL AUTO_INCREMENT,
    full_name       VARCHAR(100)  NOT NULL,
    specialization  VARCHAR(100)  NOT NULL,
    phone           VARCHAR(30)   NOT NULL,
    email           VARCHAR(150)  NULL,
    is_active       TINYINT(1)    NOT NULL DEFAULT 1,   -- inactive doctors cannot be booked
    created_at      DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (doctor_id),
    KEY idx_doctors_email (email),
    KEY idx_doctors_name (full_name)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 3. admins
-- ---------------------------------------------------------------------
CREATE TABLE admins (
    admin_id    INT  NOT NULL AUTO_INCREMENT,
    full_name   VARCHAR(100)  NOT NULL,
    email       VARCHAR(150)  NOT NULL,
    phone       VARCHAR(30)   NULL,
    created_at  DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (admin_id),
    UNIQUE KEY uq_admins_email (email)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 4. users  (login accounts; each one points at exactly one profile row)
--      Admin   account -> admin_id
--      Doctor  account -> doctor_id
--      Patient account -> patient_id
-- ---------------------------------------------------------------------
CREATE TABLE users (
    user_id        INT  NOT NULL AUTO_INCREMENT,
    name           VARCHAR(100)  NOT NULL,
    email          VARCHAR(150)  NOT NULL,
    password_hash  VARCHAR(255)  NOT NULL,              -- ASP.NET Identity hash, never plain text
    role           ENUM('Admin','Doctor','Patient') NOT NULL,
    admin_id       INT  NULL,
    doctor_id      INT  NULL,
    patient_id     INT  NULL,
    created_at     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (user_id),
    UNIQUE KEY uq_users_email (email),
    KEY idx_users_admin   (admin_id),
    KEY idx_users_doctor  (doctor_id),
    KEY idx_users_patient (patient_id),
    CONSTRAINT fk_users_admin   FOREIGN KEY (admin_id)   REFERENCES admins   (admin_id)   ON DELETE CASCADE,
    CONSTRAINT fk_users_doctor  FOREIGN KEY (doctor_id)  REFERENCES doctors  (doctor_id)  ON DELETE CASCADE,
    CONSTRAINT fk_users_patient FOREIGN KEY (patient_id) REFERENCES patients (patient_id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 5. doctor_availability  (a doctor's weekly working hours)
-- ---------------------------------------------------------------------
CREATE TABLE doctor_availability (
    availability_id  INT  NOT NULL AUTO_INCREMENT,
    doctor_id        INT  NOT NULL,
    day_of_week      ENUM('Sunday','Monday','Tuesday','Wednesday','Thursday','Friday','Saturday') NOT NULL,
    start_time       TIME          NOT NULL,
    end_time         TIME          NOT NULL,
    PRIMARY KEY (availability_id),
    KEY idx_availability_doctor (doctor_id, day_of_week),
    CONSTRAINT fk_availability_doctor FOREIGN KEY (doctor_id) REFERENCES doctors (doctor_id) ON DELETE CASCADE,
    CONSTRAINT chk_availability_times CHECK (end_time > start_time)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 6. appointments
-- ---------------------------------------------------------------------
CREATE TABLE appointments (
    appointment_id    INT  NOT NULL AUTO_INCREMENT,
    patient_id        INT  NOT NULL,
    doctor_id         INT  NOT NULL,
    appointment_date  DATETIME      NOT NULL,
    reason            VARCHAR(500)  NOT NULL,
    status            ENUM('Pending','Approved','Completed','Cancelled') NOT NULL DEFAULT 'Pending',
    created_at        DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at        DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (appointment_id),
    KEY idx_appointments_doctor_date (doctor_id, appointment_date),
    KEY idx_appointments_patient     (patient_id, appointment_date),
    KEY idx_appointments_status      (status),
    CONSTRAINT fk_appointments_patient FOREIGN KEY (patient_id) REFERENCES patients (patient_id) ON DELETE RESTRICT,
    CONSTRAINT fk_appointments_doctor  FOREIGN KEY (doctor_id)  REFERENCES doctors  (doctor_id)  ON DELETE RESTRICT
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 7. consultations  (the medical record written after a visit)
--    UNIQUE(appointment_id): one consultation record per appointment
-- ---------------------------------------------------------------------
CREATE TABLE consultations (
    consultation_id    INT  NOT NULL AUTO_INCREMENT,
    patient_id         INT  NOT NULL,
    doctor_id          INT  NOT NULL,
    appointment_id     INT  NULL,
    consultation_date  DATETIME      NOT NULL,
    diagnosis          VARCHAR(500)  NOT NULL,
    treatment_notes    TEXT          NOT NULL,
    created_at         DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (consultation_id),
    UNIQUE KEY uq_consultations_appointment (appointment_id),
    KEY idx_consultations_patient (patient_id, consultation_date),
    KEY idx_consultations_doctor  (doctor_id),
    CONSTRAINT fk_consultations_patient     FOREIGN KEY (patient_id)     REFERENCES patients     (patient_id)     ON DELETE RESTRICT,
    CONSTRAINT fk_consultations_doctor      FOREIGN KEY (doctor_id)      REFERENCES doctors      (doctor_id)      ON DELETE RESTRICT,
    CONSTRAINT fk_consultations_appointment FOREIGN KEY (appointment_id) REFERENCES appointments (appointment_id) ON DELETE SET NULL
) ENGINE=InnoDB;


-- =====================================================================
--  SAMPLE DATA
--  Appointment dates are relative to the day you run this script, so the
--  demo always has an upcoming, a "today" and a past appointment.
-- =====================================================================

SET @next_workday = CASE DAYOFWEEK(CURDATE())
                        WHEN 6 THEN DATE_ADD(CURDATE(), INTERVAL 3 DAY)   -- Friday   -> Monday
                        WHEN 7 THEN DATE_ADD(CURDATE(), INTERVAL 2 DAY)   -- Saturday -> Monday
                        ELSE        DATE_ADD(CURDATE(), INTERVAL 1 DAY) END;
SET @last_workday = CASE DAYOFWEEK(CURDATE())
                        WHEN 2 THEN DATE_SUB(CURDATE(), INTERVAL 3 DAY)   -- Monday   -> Friday
                        WHEN 1 THEN DATE_SUB(CURDATE(), INTERVAL 2 DAY)   -- Sunday   -> Friday
                        ELSE        DATE_SUB(CURDATE(), INTERVAL 1 DAY) END;

-- ----- patients (5) -----
INSERT INTO patients (patient_id, full_name, date_of_birth, gender, phone, address, notes) VALUES
 (1, 'James Desuyo',      '1990-05-14', 'Male',   '0912-345-6789', 'Liloan',    'Allergic to penicillin.'),
 (2, 'GuingGuing Poste',  '1985-11-02', 'Male',   '0967-420-6677', 'Canduman',  'Hypertension, on maintenance medication.'),
 (3, 'Mark Reyes Julian', '2015-03-22', 'Male',   '0920-555-6666', 'Talamban',  NULL),
 (4, 'Maria Clara Santos','1978-08-30', 'Female', '0935-222-1188', 'Banilad',   'Walk-in patient, no online account yet.'),
 (5, 'Ana Lim',           '2001-01-17', 'Female', '0998-777-4321', 'Mandaue',   NULL);

-- ----- doctors (3) -----
INSERT INTO doctors (doctor_id, full_name, specialization, phone, email, is_active) VALUES
 (1, 'Dr. Christianny', 'General Practice', '0917-000-0001', 'christianny@clinic.com', 1),
 (2, 'Dr. Chauncy',     'Cardiology',       '0917-000-0002', 'chauncy@clinic.com',     1),
 (3, 'Dr. Elena Ramos', 'Pediatrics',       '0917-000-0003', 'ramos@clinic.com',       1);

-- ----- admins (1) -----
INSERT INTO admins (admin_id, full_name, email, phone) VALUES
 (1, 'Clinic Admin', 'admin@clinic.com', '0917-000-0000');

-- ----- weekly schedules: Monday to Friday -----
-- Dr. Christianny: 09:00-12:00 and 13:00-17:00
INSERT INTO doctor_availability (doctor_id, day_of_week, start_time, end_time)
SELECT 1, d.day_of_week, h.start_time, h.end_time
FROM (SELECT 'Monday' AS day_of_week UNION ALL SELECT 'Tuesday' UNION ALL SELECT 'Wednesday'
      UNION ALL SELECT 'Thursday' UNION ALL SELECT 'Friday') d
CROSS JOIN (SELECT TIME '09:00' AS start_time, TIME '12:00' AS end_time
            UNION ALL SELECT TIME '13:00', TIME '17:00') h;
-- Dr. Chauncy: 10:00-16:00
INSERT INTO doctor_availability (doctor_id, day_of_week, start_time, end_time)
SELECT 2, d.day_of_week, TIME '10:00', TIME '16:00'
FROM (SELECT 'Monday' AS day_of_week UNION ALL SELECT 'Tuesday' UNION ALL SELECT 'Wednesday'
      UNION ALL SELECT 'Thursday' UNION ALL SELECT 'Friday') d;
-- Dr. Ramos: 09:00-12:00
INSERT INTO doctor_availability (doctor_id, day_of_week, start_time, end_time)
SELECT 3, d.day_of_week, TIME '09:00', TIME '12:00'
FROM (SELECT 'Monday' AS day_of_week UNION ALL SELECT 'Tuesday' UNION ALL SELECT 'Wednesday'
      UNION ALL SELECT 'Thursday' UNION ALL SELECT 'Friday') d;

-- ----- login accounts -----
-- Demo passwords:  admin@clinic.com = Admin123!   doctors = Doctor123!   patients = Patient123!
-- CHANGE OR REMOVE these before using the system for anything real.
INSERT INTO users (user_id, name, email, password_hash, role, admin_id, doctor_id, patient_id) VALUES
 (1, 'Clinic Admin',      'admin@clinic.com',       'AQAAAAEAAYagAAAAEIaWYS4w9VmsySzMKaYvOt5cLMiynrEWUftmm5nKXRMSW7eKZiFm8CwTrT+j5lPwDQ==', 'Admin',   1,    NULL, NULL),
 (2, 'Dr. Christianny',   'christianny@clinic.com', 'AQAAAAEAAYagAAAAENJXXK5Fzs45haNVTNJIbdPiib44arhYvz3AuDS1M1e3GsFS8nKO+8qjIcpfhKe70g==', 'Doctor',  NULL, 1,    NULL),
 (3, 'Dr. Chauncy',       'chauncy@clinic.com',     'AQAAAAEAAYagAAAAEDI78Cj9vubEyXtNskqpQsjYEleEY5BHd0lzDeKGLUswsgeMlRar5YWLl4MS7vDHBA==', 'Doctor',  NULL, 2,    NULL),
 (4, 'Dr. Elena Ramos',   'ramos@clinic.com',       'AQAAAAEAAYagAAAAEFc4DlSHgvqylYzniD/nJNUMvMk8ADpzn9629nqrgztaN2fOnhA6q0RemaXongm4Nw==', 'Doctor',  NULL, 3,    NULL),
 (5, 'James Desuyo',      'james@clinic.com',       'AQAAAAEAAYagAAAAEIh6FQxnlppyYOZQvQVjC8hjc/Z6dIzFivB1P057b6Wq90yCXHqmNlaOdZaYXze2dQ==', 'Patient', NULL, NULL, 1),
 (6, 'GuingGuing Poste',  'guing@clinic.com',       'AQAAAAEAAYagAAAAEOdkzZWo//viNS2vt8wZnmF9JvQuk1J1hYY5IJgjpBc9O3NoePTlfzEIVA6c+878nw==', 'Patient', NULL, NULL, 2),
 (7, 'Mark Reyes Julian', 'mark@clinic.com',        'AQAAAAEAAYagAAAAEPy0tZQSkrSkQAbIR8WWhMMtIoBvgRYVwUDsnhFsd9wkH//h28OEsDcykGE7VLj5OA==', 'Patient', NULL, NULL, 3);

-- ----- appointments (one of every status) -----
INSERT INTO appointments (appointment_id, patient_id, doctor_id, appointment_date, reason, status) VALUES
 (1, 1, 1, TIMESTAMP(@next_workday, '09:00:00'), 'Follow-up check-up',               'Pending'),
 (2, 2, 2, TIMESTAMP(@next_workday, '10:30:00'), 'Blood pressure monitoring',        'Approved'),
 (3, 2, 1, TIMESTAMP(CURDATE(),     '09:30:00'), 'Hypertension review',              'Approved'),
 (4, 1, 1, TIMESTAMP(@last_workday, '09:00:00'), 'Cough and runny nose',             'Completed'),
 (5, 3, 3, TIMESTAMP(@last_workday, '10:00:00'), 'Fever and sore throat',            'Completed'),
 (6, 4, 2, TIMESTAMP(@last_workday, '11:00:00'), 'Chest discomfort follow-up',       'Completed'),
 (7, 5, 1, TIMESTAMP(@next_workday, '14:00:00'), 'Skin rash',                        'Cancelled'),
 (8, 3, 3, TIMESTAMP(@next_workday, '09:30:00'), 'Vaccination schedule check',       'Pending');

-- ----- consultation records for the completed visits -----
INSERT INTO consultations (consultation_id, patient_id, doctor_id, appointment_id, consultation_date, diagnosis, treatment_notes) VALUES
 (1, 1, 1, 4, TIMESTAMP(@last_workday, '09:00:00'), 'Seasonal allergic rhinitis',
     'Antihistamine for 7 days. Return if symptoms persist.'),
 (2, 3, 3, 5, TIMESTAMP(@last_workday, '10:00:00'), 'Acute pharyngitis',
     'Paracetamol every 6 hours as needed, plenty of fluids and rest. Review in 3 days if fever continues.'),
 (3, 4, 2, 6, TIMESTAMP(@last_workday, '11:00:00'), 'Costochondritis (non-cardiac chest pain)',
     'ECG normal. Ibuprofen with food for 5 days. Avoid heavy lifting; return immediately if pain spreads or breathing worsens.');
