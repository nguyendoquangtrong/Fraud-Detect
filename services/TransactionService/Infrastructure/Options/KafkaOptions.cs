using System.ComponentModel.DataAnnotations;
namespace Application.Options;

public sealed class KafkaTopicOptions
{
    [Required] public string Requested { get; set; } = "";
    [Required] public string Scored    { get; set; } = "";
    [Required] public string Decision  { get; set; } = "";
    [Required] public string Recorded  { get; set; } = "";
}

public sealed class KafkaOptions
{
    [Required] public string Broker { get; set; } = "";
    [Required] public KafkaTopicOptions Topics { get; set; } = new();
}
