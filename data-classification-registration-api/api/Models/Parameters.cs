using System;

namespace api.Models
{
    public class QueryParameters
    {
        public int? year { get; set; }
        public string? departMent { get; set; }
        public string? documentName { get; set; }
        public string? status { get; set; }
        public int? pageNumber { get; set; }
        public int? pageSize { get; set; }
        public string? makerCode { get; set; }
        public string? systemName { get; set; }
        public DateTime? dateFrom { get; set; }
        public DateTime? dateTo { get; set; }
        public string? sortBy { get; set; }
        public bool sortDesc { get; set; } = false;
        public string? keyword { get; set; }
        public string? classificationLevel { get; set; }
        public string? dataRole { get; set; }
        public string? isExecuted { get; set; }
        public int? month { get; set; }
        public string? user { get; set; }
        public string? activity { get; set; }
        public string? severity { get; set; }
        public string? action { get; set; }
    }
}