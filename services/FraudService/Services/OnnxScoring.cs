// services/FraudService/Services/OnnxScoring.cs
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace FraudService.Services;

public class OnnxScoring : IDisposable
{
    private readonly InferenceSession _session;

    public OnnxScoring(string modelPath)
    {
        if (string.IsNullOrWhiteSpace(modelPath) || !File.Exists(modelPath))
            throw new FileNotFoundException($"ONNX model not found at: {modelPath}");
        _session = new InferenceSession(modelPath);

        Console.WriteLine("== ONNX Inputs ==");
        foreach (var kv in _session.InputMetadata)
            Console.WriteLine($"  {kv.Key} : {kv.Value.ElementType} [{string.Join(",", kv.Value.Dimensions ?? Array.Empty<int>())}]");
        Console.WriteLine("== ONNX Outputs ==");
        foreach (var kv in _session.OutputMetadata)
            Console.WriteLine($"  {kv.Key} : {kv.Value.ElementType} [{string.Join(",", kv.Value.Dimensions ?? Array.Empty<int>())}]");
    }

   public (double risk, string decision) Score(float[] features, double block=0.80, double review=0.50)
{
    var inputName = _session.InputMetadata.Keys.First();
    var tensor = new DenseTensor<float>(features, new[] { 1, features.Length });
    using var results = _session.Run(new[] { NamedOnnxValue.CreateFromTensor(inputName, tensor) });

    // Lấy outputs
    var probsOut  = results.FirstOrDefault(r => r.Name.Contains("prob", StringComparison.OrdinalIgnoreCase))
                    ?? results.FirstOrDefault(r => r.Name.Contains("variable", StringComparison.OrdinalIgnoreCase))
                    ?? results.First(); // fallback
    var labelOut  = results.FirstOrDefault(r => r.Name.Equals("label", StringComparison.OrdinalIgnoreCase));

    // Đọc mảng xác suất
    float[] arr =
        probsOut.Value is Tensor<float> tf ? tf.ToArray()
      : probsOut.Value is IEnumerable<float> en ? en.ToArray()
      : new float[] { 0.0f, 0.0f };

    // Argmax
    int idxMax = arr.Length > 0 ? Array.IndexOf(arr, arr.Max()) : 1;

    // Suy mapping dựa vào label (nếu có)
    int idxLabel1 = 1; // mặc định
    if (labelOut?.Value is Tensor<Int64> tl)
    {
        var predLabel = (int)tl.ToArray().FirstOrDefault(); // 0 hoặc 1
        // Nếu argmax không trùng label dự đoán, hiểu là lớp ở arr[] bị đảo
        // Với 2 lớp, chỉ cần xét các trường hợp đối xứng:
        if (predLabel == 1 && idxMax == 0) idxLabel1 = 0;
        else if (predLabel == 0 && idxMax == 1) idxLabel1 = 0; // khi class 0 ở vị trí 1 => class 1 ở vị trí 0
        else idxLabel1 = 1; // còn lại: class 1 ở vị trí 1
    }

    double pFraud = 0.0;
    if (arr.Length == 1) pFraud = arr[0];
    else if (arr.Length >= 2) pFraud = arr[idxLabel1];

    var decision = pFraud >= block ? "BLOCK" : (pFraud >= review ? "REVIEW" : "ALLOW");
    return (pFraud, decision);
}

    public void Dispose() => _session.Dispose();
}
