using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace CrimeSearch.Business.Models.Response
{
    public class StreetCrimesResponse
    {
        [JsonPropertyName("category")]
        public string Category { get; set; } = "";

        [JsonPropertyName("month")]
        public string Month { get; set; } = "";
    }
}
