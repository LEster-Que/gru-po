using System.Data.Common;
using gru_po.Models;

namespace gru_po.Services
{
    // Doctors (table "doctors") and their weekly schedule (table "doctor_availability").
    public class DoctorStore
    {
        private const string Columns = "doctor_id, full_name, specialization, phone, email, is_active";
        private readonly Db _db;

        public DoctorStore(Db db) => _db = db;

        public List<Doctor> GetAll()
        {
            var doctors = _db.Query($"SELECT {Columns} FROM doctors ORDER BY full_name", Map);
            var slots = _db.Query(
                @"SELECT doctor_id, day_of_week, start_time, end_time
                  FROM doctor_availability ORDER BY doctor_id, day_of_week, start_time",
                MapSlot);

            foreach (var doctor in doctors)
                doctor.Availability = slots.Where(s => s.DoctorId == doctor.Id).Select(s => s.Slot).ToList();
            return doctors;
        }

        public Doctor? Get(int id)
        {
            var doctor = _db.Query($"SELECT {Columns} FROM doctors WHERE doctor_id = @id", Map, ("@id", id))
                            .FirstOrDefault();
            if (doctor == null) return null;

            doctor.Availability = _db.Query(
                @"SELECT doctor_id, day_of_week, start_time, end_time
                  FROM doctor_availability WHERE doctor_id = @id ORDER BY day_of_week, start_time",
                MapSlot, ("@id", id)).Select(s => s.Slot).ToList();
            return doctor;
        }

        public Doctor Add(Doctor doctor)
        {
            doctor.Id = (int)_db.Insert(
                @"INSERT INTO doctors (full_name, specialization, phone, email, is_active)
                  VALUES (@name, @spec, @phone, @email, @active)",
                ("@name", doctor.FullName), ("@spec", doctor.Specialization), ("@phone", doctor.Phone),
                ("@email", doctor.Email), ("@active", doctor.IsActive));

            if (doctor.Availability.Count > 0) SetAvailability(doctor.Id, doctor.Availability);
            return doctor;
        }

        // Updates the profile only; the schedule is changed with SetAvailability
        public bool Update(Doctor updated) =>
            _db.Execute(
                @"UPDATE doctors SET full_name = @name, specialization = @spec, phone = @phone,
                                     email = @email, is_active = @active
                  WHERE doctor_id = @id",
                ("@id", updated.Id), ("@name", updated.FullName), ("@spec", updated.Specialization),
                ("@phone", updated.Phone), ("@email", updated.Email), ("@active", updated.IsActive)) > 0;

        // Replaces the whole schedule with a new list (all-or-nothing)
        public bool SetAvailability(int id, List<AvailabilitySlot> slots) =>
            _db.InTransaction(session =>
            {
                if (session.Query("SELECT 1 FROM doctors WHERE doctor_id = @id", _ => true, ("@id", id)).Count == 0)
                    return false;

                session.Execute("DELETE FROM doctor_availability WHERE doctor_id = @id", ("@id", id));
                foreach (var slot in slots)
                {
                    session.Execute(
                        @"INSERT INTO doctor_availability (doctor_id, day_of_week, start_time, end_time)
                          VALUES (@id, @day, @start, @end)",
                        ("@id", id), ("@day", slot.Day.ToString()),
                        ("@start", slot.StartTime.ToTimeSpan()), ("@end", slot.EndTime.ToTimeSpan()));
                }
                return true;
            });

        // The schedule rows go with the doctor (ON DELETE CASCADE)
        public bool Delete(int id) =>
            _db.Execute("DELETE FROM doctors WHERE doctor_id = @id", ("@id", id)) > 0;

        private static Doctor Map(DbDataReader r) => new()
        {
            Id = r.Get<int>("doctor_id"),
            FullName = r.GetString(r.GetOrdinal("full_name")),
            Specialization = r.GetString(r.GetOrdinal("specialization")),
            Phone = r.GetString(r.GetOrdinal("phone")),
            Email = r.GetStringOrNull("email"),
            IsActive = r.GetBoolean(r.GetOrdinal("is_active"))
        };

        private static (int DoctorId, AvailabilitySlot Slot) MapSlot(DbDataReader r) =>
            (r.Get<int>("doctor_id"), new AvailabilitySlot
            {
                Day = r.GetEnum<DayOfWeek>("day_of_week"),
                StartTime = TimeOnly.FromTimeSpan(r.Get<TimeSpan>("start_time")),
                EndTime = TimeOnly.FromTimeSpan(r.Get<TimeSpan>("end_time"))
            });
    }
}
