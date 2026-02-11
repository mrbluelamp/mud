using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Net;

public enum ServiceStatus
{
    Red,
    Yellow,
    Green
}

public class Service
{
    public string Name { get; set; }
    public string Url { get; set; }
    public ServiceStatus Status { get; set; }
}

public static class StatusPageBuilder
{
    public static void CreateHtml(List<Service> services, string outputPath)
    {
        StringBuilder html = new StringBuilder();

        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html>");
        html.AppendLine("<head>");
        html.AppendLine("<meta charset=\"UTF-8\">");
        html.AppendLine("<meta http-equiv=\"refresh\" content=\"60\">");
        html.AppendLine("<title>Status Page</title>");

        html.AppendLine("<style>");
        html.AppendLine("body { font-family: Arial; background:#fafafa; }");
        html.AppendLine("table { border-collapse: collapse; width:100%; margin-top:8px; }");
        html.AppendLine("th, td { border:1px solid #ddd; padding:8px; }");
        html.AppendLine("th { background:#f2f2f2; }");
        html.AppendLine(".status-circle { width:14px; height:14px; border-radius:50%; display:inline-block; }");
        html.AppendLine(".green { background:#28a745; }");
        html.AppendLine(".yellow { background:#ffc107; }");
        html.AppendLine(".red { background:#dc3545; }");
        html.AppendLine("summary { font-weight:bold; cursor:pointer; padding:6px; }");
        html.AppendLine("</style>");

        html.AppendLine("<script>");
        html.AppendLine("window.onload = function() {");
        html.AppendLine("  var sections = document.getElementsByTagName('details');");
        html.AppendLine("  for (var i = 0; i < sections.length; i++) {");
        html.AppendLine("    if (sections[i].getAttribute('data-has-error') === 'true') {");
        html.AppendLine("      sections[i].open = true;");
        html.AppendLine("    }");
        html.AppendLine("  }");
        html.AppendLine("};");
        html.AppendLine("</script>");

        html.AppendLine("</head>");
        html.AppendLine("<body>");

        html.AppendLine("<h2>Project Status</h2>");
        html.AppendLine("<p>Last Updated: " + DateTime.UtcNow.ToString("u") + "</p>");

        AppendServiceSection(html, services, "All Services");

        html.AppendLine("</body>");
        html.AppendLine("</html>");

        File.WriteAllText(outputPath, html.ToString(), Encoding.UTF8);
    }

    private static void AppendServiceSection(StringBuilder html, List<Service> services, string title)
    {
        bool hasError = false;

        foreach (Service service in services)
        {
            if (service.Status == ServiceStatus.Red)
            {
                hasError = true;
                break;
            }
        }

        html.AppendLine("<details data-has-error=\"" + hasError.ToString().ToLower() + "\">");
        html.AppendLine("<summary>" + title + " (" + services.Count.ToString() + ")</summary>");

        html.AppendLine("<table>");
        html.AppendLine("<tr>");
        html.AppendLine("<th>Name</th>");
        html.AppendLine("<th>Link</th>");
        html.AppendLine("<th>Status</th>");
        html.AppendLine("</tr>");

        foreach (Service service in services)
        {
            html.AppendLine("<tr>");
            html.AppendLine("<td>" + WebUtility.HtmlEncode(service.Name) + "</td>");
            html.AppendLine("<td><a href=\"" +
                WebUtility.HtmlEncode(service.Url) +
                "\" target=\"_blank\">Open</a></td>");
            html.AppendLine("<td>" + BuildStatusCircle(service.Status) + "</td>");
            html.AppendLine("</tr>");
        }

        html.AppendLine("</table>");
        html.AppendLine("</details>");
    }

    private static string BuildStatusCircle(ServiceStatus status)
    {
        string cssClass;

        if (status == ServiceStatus.Green)
        {
            cssClass = "green";
        }
        else if (status == ServiceStatus.Yellow)
        {
            cssClass = "yellow";
        }
        else
        {
            cssClass = "red";
        }

        return "<span class=\"status-circle " + cssClass +
               "\" title=\"" + status.ToString() + "\"></span>";
    }
}

public class Program
{
    public static void Main(string[] args)
    {
        List<Service> services = new List<Service>();

        services.Add(new Service
        {
            Name = "Google",
            Url = "https://google.com",
            Status = ServiceStatus.Green
        });

        services.Add(new Service
        {
            Name = "Internal API",
            Url = "https://internal.company.com",
            Status = ServiceStatus.Red
        });

        services.Add(new Service
        {
            Name = "Dev Server",
            Url = "https://dev.company.com",
            Status = ServiceStatus.Yellow
        });

        StatusPageBuilder.CreateHtml(services, "status.html");

        Console.WriteLine("status.html generated.");
    }
}
