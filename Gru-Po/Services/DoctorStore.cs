using gru_po.Models;
using MySqlConnector;

namespace gru_po.Services
{
    public class DoctorStore
    {
        private readonly ClinicDb? _db;
        private readonly List<Doctor> _doctors = new();
        private readonly object _lock = new();
        private int _nextId = 1;

        public DoctorStore(ClinicDb? db = null)
        {
            _db = db;
        }

        public List<Doctor> GetAll()
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                var doctors = new List<Doctor>();
                using (var cmd = new MySqlCommand(
                    @"SELECT doctor_id, full_name, specialization, phone, email, is_active
                      FROM doctors ORDER BY full_name;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read()) doctors.Add(ReadDoctor(reader));
                }

                var byId = doctors.ToDictionary(d => d.Id);
                using (var cmd = new MySqlCommand(
                    @"SELECT doctor_id, day_of_week, start_time, end_time
                      FROM doctor_availability ORDER BY doctor_id, day_of_week, start_time;", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var docId = reader.GetInt32("doctor_id");
                        if (byId.TryGetValue(docId, out var doc))
                            doc.Availability.Add(ReadSlot(reader));
                    }
                }
                return doctors;
            }

            lock (_lock) return _doctors.OrderBy(d => d.FullName).ToList();
        }

        public Doctor? Get(int id)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                Doctor? doc;
                using (var cmd = new MySqlCommand(
                    @"SELECT doctor_id, full_name, specialization, phone, email, is_active
                      FROM doctors WHERE doctor_id = @id LIMIT 1;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using var reader = cmd.ExecuteReader();
                    doc = reader.Read() ? ReadDoctor(reader) : null;
                }
                if (doc == null) return null;

                using (var cmd = new MySqlCommand(
                    @"SELECT day_of_week, start_time, end_time
                      FROM doctor_availability WHERE doctor_id = @id ORDER BY day_of_week, start_time;", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read()) doc.Availability.Add(ReadSlot(reader));
                }
                return doc;
            }

            lock (_lock) return _doctors.FirstOrDefault(d => d.Id == id);
        }

        public Doctor Add(Doctor doctor)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var tx = conn.BeginTransaction();
                using (var cmd = new MySqlCommand(
                    @"INSERT INTO doctors (full_name, specialization, phone, email, is_active)
                      VALUES (@name, @spec, @phone, @email, @active);
                      SELECT LAST_INSERT_ID();", conn, tx))
                {
                    cmd.Parameters.AddWithValue("@name", doctor.FullName);
                    cmd.Parameters.AddWithValue("@spec", doctor.Specialization);
                    cmd.Parameters.AddWithValue("@phone", doctor.Phone);
                    cmd.Parameters.AddWithValue("@email", (object?)doctor.Email ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@active", doctor.IsActive);
                    doctor.Id = Convert.ToInt32(cmd.ExecuteScalar());
                }

                InsertSlots(conn, tx, doctor.Id, doctor.Availability);
                tx.Commit();
                return doctor;
            }

            lock (_lock)
            {
                doctor.Id = _nextId++;
                _doctors.Add(doctor);
                return doctor;
            }
        }

        // Updates the profile only; the schedule is changed with SetAvailability
        public bool Update(Doctor updated)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand(
                    @"UPDATE doctors
                      SET full_name = @name, specialization = @spec, phone = @phone, email = @email, is_active = @active
                      WHERE doctor_id = @id;", conn);
                cmd.Parameters.AddWithValue("@id", updated.Id);
                cmd.Parameters.AddWithValue("@name", updated.FullName);
                cmd.Parameters.AddWithValue("@spec", updated.Specialization);
                cmd.Parameters.AddWithValue("@phone", updated.Phone);
                cmd.Parameters.AddWithValue("@email", (object?)updated.Email ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@active", updated.IsActive);
                return cmd.ExecuteNonQuery() > 0;
            }

            lock (_lock)
            {
                var existing = _doctors.FirstOrDefault(d => d.Id == updated.Id);
                if (existing == null) return false;

                existing.FullName = updated.FullName;
                existing.Specialization = updated.Specialization;
                existing.Phone = updated.Phone;
                existing.Email = updated.Email;
                existing.IsActive = updated.IsActive;
                return true;
            }
        }

        // Replaces the whole schedule with a new list
        public bool SetAvailability(int id, List<AvailabilitySlot> slots)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var tx = conn.BeginTransaction();
                using (var check = new MySqlCommand("SELECT 1 FROM doctors WHERE doctor_id = @id LIMIT 1;", conn, tx))
                {
                    check.Parameters.AddWithValue("@id", id);
                    if (check.ExecuteScalar() == null) return false;
                }

                using (var del = new MySqlCommand("DELETE FROM doctor_availability WHERE doctor_id = @id;", conn, tx))
                {
                    del.Parameters.AddWithValue("@id", id);
                    del.ExecuteNonQuery();
                }

                InsertSlots(conn, tx, id, slots);
                tx.Commit();
                return true;
            }

            lock (_lock)
            {
                var existing = _doctors.FirstOrDefault(d => d.Id == id);
                if (existing == null) return false;

                existing.Availability = slots;
                return true;
            }
        }

        public bool Delete(int id)
        {
            if (_db is { IsEnabled: true })
            {
                using var conn = _db.OpenConnection();
                using var cmd = new MySqlCommand("DELETE FROM doctors WHERE doctor_id = @id;", conn);
                cmd.Parameters.AddWithValue("@id", id);
                return cmd.ExecuteNonQuery() > 0;
            }

            lock (_lock) return _doctors.RemoveAll(d => d.Id == id) > 0;
        }

        private static void InsertSlots(MySqlConnection conn, MySqlTransaction tx, int doctorId, IEnumerable<AvailabilitySlot> slots)
        {
            foreach (var slot in slots)
            {
                using var cmd = new MySqlCommand(
                    @"INSERT INTO doctor_availability (doctor_id, day_of_week, start_time, end_time)
                      VALUES (@docId, @day, @start, @end);", conn, tx);
                cmd.Parameters.AddWithValue("@docId", doctorId);
                cmd.Parameters.AddWithValue("@day", slot.Day.ToString());
                cmd.Parameters.AddWithValue("@start", slot.StartTime.ToTimeSpan());
                cmd.Parameters.AddWithValue("@end", slot.EndTime.ToTimeSpan());
                cmd.ExecuteNonQuery();
            }
        }

        private static Doctor ReadDoctor(MySqlDataReader reader) => new()
        {
            Id = reader.GetInt32("doctor_id"),
            FullName = reader.GetString("full_name"),
            Specialization = reader.GetString("specialization"),
            Phone = reader.GetString("phone"),
            Email = reader.IsDBNull(reader.GetOrdinal("email")) ? null : reader.GetString("email"),
            IsActive = reader.GetBoolean("is_active")
        };

        private static AvailabilitySlot ReadSlot(MySqlDataReader reader) => new()
        {
            Day = Enum.Parse<DayOfWeek>(reader.GetString("day_of_week")),
            StartTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan("start_time")),
            EndTime = TimeOnly.FromTimeSpan(reader.GetTimeSpan("end_time"))
        };
    }
}
