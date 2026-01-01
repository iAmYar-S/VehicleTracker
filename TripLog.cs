using SQLite; // Needed for attributes

namespace VehicleTracker
{
    public class TripLog
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string TripId { get; set; }   // The user-defined ID
        public string Coordinates { get; set; } // "Lat, Long"
        public string Address { get; set; }
        public DateTime Timestamp { get; set; }
    }
}