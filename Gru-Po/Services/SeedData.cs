using gru_po.Models;

namespace gru_po.Services
{
    // Sample data loaded every time the app starts, so there is something to work with.
    // Because nothing is saved (no database yet), anything you add is lost on restart.
    public static class SeedData
    {
        public static void Load(IServiceProvider services)
        {
            var users = services.GetRequiredService<UserStore>();
            if (users.AnyUsers()) return;

            var patients = services.GetRequiredService<PatientStore>();
            var doctors = services.GetRequiredService<DoctorStore>();
            var appointments = services.GetRequiredService<AppointmentStore>();
            var consultations = services.GetRequiredService<ConsultationStore>();

            // ----- patients (ids 1-3) -----
            var james = patients.Add(new Patient { FullName = "James Desuyo", DateOfBirth = new DateTime(1990, 5, 14), Gender = "Male", Phone = "0912-345-6789", Address = "Liloan", Notes = "Allergic to her." });
            var guing = patients.Add(new Patient { FullName = "GuingGuing Poste", DateOfBirth = new DateTime(1985, 11, 2), Gender = "Male", Phone = "0967-420-6677", Address = "Canduman", Notes = "Hypertension, on maintenance medication." });
            patients.Add(new Patient { FullName = "Mark Reyes Julian", DateOfBirth = new DateTime(2015, 3, 22), Gender = "Male", Phone = "0920-555-6666", Address = "Talamban", Notes = null });

            // ----- doctors (ids 1-2) with weekly schedules -----
            var christianny = doctors.Add(new Doctor
            {
                FullName = "Dr. Christianny",
                Specialization = "General Practice",
                Phone = "0917-000-0001",
                Email = "christianny@clinic.com",
                Availability = Weekdays((new TimeOnly(9, 0), new TimeOnly(12, 0)), (new TimeOnly(13, 0), new TimeOnly(17, 0)))
            });
            var chauncy = doctors.Add(new Doctor
            {
                FullName = "Dr. Chauncy",
                Specialization = "Cardiology",
                Phone = "0917-000-0002",
                Email = "chauncy@clinic.com",
                Availability = Weekdays((new TimeOnly(10, 0), new TimeOnly(16, 0)))
            });

            // ----- appointments (ids 1-3) -----
            var nextWorkday = NextWorkday(DateTime.Today);
            var lastWorkday = PreviousWorkday(DateTime.Today);

            appointments.Add(new Appointment { PatientId = james.Id, DoctorId = christianny.Id, AppointmentDate = nextWorkday.AddHours(9), Reason = "Follow-up check-up", Status = AppointmentStatus.Pending });
            appointments.Add(new Appointment { PatientId = guing.Id, DoctorId = chauncy.Id, AppointmentDate = nextWorkday.AddHours(10.5), Reason = "Blood pressure monitoring", Status = AppointmentStatus.Approved });
            appointments.Add(new Appointment { PatientId = guing.Id, DoctorId = christianny.Id, AppointmentDate = DateTime.Today.AddHours(9.5), Reason = "Hypertension review", Status = AppointmentStatus.Approved });
            var past = appointments.Add(new Appointment { PatientId = james.Id, DoctorId = christianny.Id, AppointmentDate = lastWorkday.AddHours(9), Reason = "Cough and runny nose", Status = AppointmentStatus.Completed });

            // ----- a consultation record for the completed visit -----
            consultations.Add(new Consultation
            {
                PatientId = james.Id,
                DoctorId = christianny.Id,
                AppointmentId = past.Id,
                ConsultationDate = past.AppointmentDate,
                Diagnosis = "Seasonal allergic rhinitis",
                TreatmentNotes = "Antihistamine for 7 days. Return if symptoms persist."
            });

            // ----- demo accounts (CHANGE OR REMOVE before using this for anything real) -----
            users.Create("Clinic Admin", "admin@clinic.com", "Admin123!", UserRole.Admin);
            users.Create(christianny.FullName, "christianny@clinic.com", "Doctor123!", UserRole.Doctor, doctorId: christianny.Id);
            users.Create(chauncy.FullName, "chauncy@clinic.com", "Doctor123!", UserRole.Doctor, doctorId: chauncy.Id);
            users.Create(james.FullName, "james@clinic.com", "Patient123!", UserRole.Patient, patientId: james.Id);
        }

        // The same working hours Monday to Friday
        private static List<AvailabilitySlot> Weekdays(params (TimeOnly Start, TimeOnly End)[] hours)
        {
            var slots = new List<AvailabilitySlot>();
            for (var day = DayOfWeek.Monday; day <= DayOfWeek.Friday; day++)
                foreach (var (start, end) in hours)
                    slots.Add(new AvailabilitySlot { Day = day, StartTime = start, EndTime = end });
            return slots;
        }

        private static DateTime NextWorkday(DateTime from)
        {
            var day = from.Date.AddDays(1);
            while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) day = day.AddDays(1);
            return day;
        }

        private static DateTime PreviousWorkday(DateTime from)
        {
            var day = from.Date.AddDays(-1);
            while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) day = day.AddDays(-1);
            return day;
        }
    }
}
