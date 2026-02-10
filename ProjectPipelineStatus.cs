using System.Windows.Media;

namespace GitLabPipelineMonitor
{
    public class ProjectPipelineStatus
    {
        public string ProjectName { get; set; }
        public string GroupName { get; set; }
        public string Branch { get; set; }
        public int PipelineId { get; set; }
        public string PipelineUrl { get; set; }
        public Brush StatusBrush { get; set; }
        public string Status { get; set; }
    }
}
