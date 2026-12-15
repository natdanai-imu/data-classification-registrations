namespace api.Models
{
    public class CloneRequestDto
    {
        public List<string> SelectedIds { get; set; } = new List<string>();
        public int TargetYear { get; set; } 
    }
}