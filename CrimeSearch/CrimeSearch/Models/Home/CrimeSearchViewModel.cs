using CrimeSearch.Attributes;
using CrimeSearch.Business.Models.Response;
using System.ComponentModel.DataAnnotations;

namespace CrimeSearch.Models.Home
{
    public class CrimeSearchViewModel
    {
        [Required(ErrorMessage = "Please enter a latitude.")]
        [Range(49.0, 61.0, ErrorMessage = "Latitude must be between 49 and 61.")]
        public double? Latitude { get; set; }

        [Required(ErrorMessage = "Please enter a longitude.")]
        [Range(-9.0, 2.0, ErrorMessage = "Longitude must be between -9 and 2.")]
        public double? Longitude { get; set; }

        [Required(ErrorMessage = "Please select a month.")]
        [NotInFutureMonth]
        public string? Month { get; set; }

        public List<CrimeSummary>? Results { get; set; }
    }
}
