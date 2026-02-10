using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.ComponentModel;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace GitLabPipelineMonitor
{
    public partial class MainWindow : Window
    {
        private const string GitLabApi = "https://gitlab.com/api/v4";
        private const string PrivateToken = "PUT_YOUR_TOKEN_HERE";
        private const int RefreshSeconds = 60;

        private DispatcherTimer refreshTimer;
        private Dictionary<string, string> lastStatuses;

        private string filterText = "";

        public ObservableCollection<ProjectPipelineStatus> Projects { get; set; }
        public ICollectionView ProjectsView { get; set; }

        public MainWindow()
        {
            InitializeComponent();

            lastStatuses = new Dictionary<string, string>();

            Projects = new ObservableCollection<ProjectPipelineStatus>();
            ProjectsView = CollectionViewSource.GetDefaultView(Projects);
            ProjectsView.GroupDescriptions.Add(
                new PropertyGroupDescription("GroupName"));
            ProjectsView.Filter = FilterProject;

            DataContext = this;

            Loaded += async (s, e) =>
            {
                await LoadAllPipelines();
                StartAutoRefresh();
            };
        }

        private void StartAutoRefresh()
        {
            refreshTimer = new DispatcherTimer();
            refreshTimer.Interval = TimeSpan.FromSeconds(RefreshSeconds);
            refreshTimer.Tick += async (s, e) => await LoadAllPipelines();
            refreshTimer.Start();
        }

        private async Task LoadAllPipelines()
        {
            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("PRIVATE-TOKEN", PrivateToken);

                HttpResponseMessage response =
                    await client.GetAsync(GitLabApi + "/projects?membership=true&per_page=100");

                string json = await response.Content.ReadAsStringAsync();
                JsonDocument doc = JsonDocument.Parse(json);

                List<Task<ProjectPipelineStatus>> tasks =
                    doc.RootElement.EnumerateArray()
                        .Select(p => LoadProjectPipeline(client, p))
                        .ToList();

                ProjectPipelineStatus[] results = await Task.WhenAll(tasks);

                Projects.Clear();

                foreach (ProjectPipelineStatus item in results)
                {
                    Projects.Add(item);

                    string key = item.GroupName + "/" + item.ProjectName;

                    if (item.Status == "failed")
                    {
                        if (!lastStatuses.ContainsKey(key) ||
                            lastStatuses[key] != "failed")
                        {
                            ShowFailureNotification(item);
                        }
                    }

                    lastStatuses[key] = item.Status;
                }
            }
        }

        private async Task<ProjectPipelineStatus> LoadProjectPipeline(
            HttpClient client, JsonElement project)
        {
            int id = project.GetProperty("id").GetInt32();
            string name = project.GetProperty("name").GetString();
            string group = project.GetProperty("namespace").GetProperty("full_path").GetString();

            HttpResponseMessage pipelineResponse =
                await client.GetAsync(GitLabApi + "/projects/" + id + "/pipelines?per_page=1");

            string pipelineJson = await pipelineResponse.Content.ReadAsStringAsync();
            JsonDocument pipelineDoc = JsonDocument.Parse(pipelineJson);

            Brush brush = Brushes.Gray;
            string status = "none";
            string branch = "";
            int pipelineId = 0;
            string pipelineUrl = "";

            if (pipelineDoc.RootElement.GetArrayLength() > 0)
            {
                JsonElement pipeline = pipelineDoc.RootElement[0];
                status = pipeline.GetProperty("status").GetString();
                branch = pipeline.GetProperty("ref").GetString();
                pipelineId = pipeline.GetProperty("id").GetInt32();
                pipelineUrl = pipeline.GetProperty("web_url").GetString();

                if (status == "success") brush = Brushes.Green;
                else if (status == "failed") brush = Brushes.Red;
                else brush = Brushes.Orange;
            }

            return new ProjectPipelineStatus
            {
                ProjectName = name,
                GroupName = group,
                Branch = branch,
                PipelineId = pipelineId,
                PipelineUrl = pipelineUrl,
                StatusBrush = brush,
                Status = status
            };
        }

        private bool FilterProject(object obj)
        {
            if (string.IsNullOrWhiteSpace(filterText))
                return true;

            ProjectPipelineStatus item = obj as ProjectPipelineStatus;

            return item.ProjectName.ToLowerInvariant().Contains(filterText) ||
                   item.GroupName.ToLowerInvariant().Contains(filterText) ||
                   item.Branch.ToLowerInvariant().Contains(filterText);
        }

        private void Filter_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            System.Windows.Controls.TextBox box =
                sender as System.Windows.Controls.TextBox;

            filterText = box.Text.ToLowerInvariant();
            ProjectsView.Refresh();
        }

        private void ShowFailureNotification(ProjectPipelineStatus project)
        {
            Dispatcher.Invoke(() =>
            {
                MessageBox.Show(
                    "Pipeline failed:\n" +
                    project.ProjectName + " (" + project.Branch + ")",
                    "GitLab Pipeline Failure",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            });
        }

        private void Row_DoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (ProjectsView.CurrentItem is ProjectPipelineStatus item &&
                !string.IsNullOrEmpty(item.PipelineUrl))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = item.PipelineUrl,
                    UseShellExecute = true
                });
            }
        }
    }
}
