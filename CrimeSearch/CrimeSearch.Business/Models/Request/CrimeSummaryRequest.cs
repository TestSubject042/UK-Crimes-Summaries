using System;
using System.Collections.Generic;
using System.Text;

namespace CrimeSearch.Business.Models.Request
{
    public class CrimeSummaryRequest
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string Month { get; set; }
    }
}
