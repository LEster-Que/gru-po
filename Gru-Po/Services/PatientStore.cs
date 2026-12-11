using gru_po.Models;

namespace gru_po.Services
{
    // Patient records, saved in the MySQL "patients" table.
    public class PatientStore
    {
        private const string Columns = "patient_id, full_name, date_of_birth, gender, phone, address, notes";
        private readonly Db _db;

        public PatientStore(Db db) => _db = db;

        public List<Patient> GetAll() =>
            _db.Query($"SELECT {Columns} FROM patients ORDER BY full_name", Map);

        public Patient? Get(int id) =>
            _db.Query($"SELECT {Columns} FROM patients WHERE patient_id = @id", Map, ("@id", id)).FirstOrDefault();

        public Patient Add(Patient patient)
        {
            patient.Id = (int)_db.Insert(
                @"INSERT INTO patients (full_name, date_of_birth, gender, phone, address, notes)
                  VALUES (@name, @dob, @gender, @phone, @address, @notes)",
                ("@name", patient.FullName), ("@dob", patient.DateOfBirth.Date), ("@gender", patient.Gender),
                ("@phone", patient.Phone), ("@address", patient.Address), ("@notes", patient.Notes));
            return patient;
        }

        public bool Update(Patient updated) =>
            _db.Execute(
                @"UPDATE patients SET full_name = @name, date_of_birth = @dob, gender = @gender,
                                      phone = @phone, address = @address, notes = @notes
                  WHERE patient_id = @id",
                ("@id", updated.Id), ("@name", updated.FullName), ("@dob", updated.DateOfBirth.Date),
                ("@gender", updated.Gender), ("@phone", updated.Phone), ("@address", updated.Address),
                ("@notes", updated.Notes)) > 0;

        public bool Delete(int id) =>
            _db.Execute("DELETE FROM patients WHERE patient_id = @id", ("@id", id)) > 0;

        private static Patient Map(System.Data.Common.DbDataReader r) => new()
        {
            Id = r.Get<int>("patient_id"),
            FullName = r.GetString(r.GetOrdinal("full_name")),
            DateOfBirth = r.GetDateTime(r.GetOrdinal("date_of_birth")),
            Gender = r.GetString(r.GetOrdinal("gender")),
            Phone = r.GetString(r.GetOrdinal("phone")),
            Address = r.GetStringOrNull("address"),
            Notes = r.GetStringOrNull("notes")
        };
    }
}
