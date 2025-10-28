using System.ComponentModel.DataAnnotations;
namespace Application.Options;
public class FraudOptions
{
    public string BaseUrl { get; set; } = "http://localhost:8080";
    public float Threshold { get; set; } = 0.80f;
}