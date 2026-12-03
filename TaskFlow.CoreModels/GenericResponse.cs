namespace TaskFlow.CoreModels;

public class GenericResponse<T>
{
    public bool Status { get; set; }
    public T? Data { get; set; }
    public string? Message { get; set; }
}

public sealed class GenericResponse : GenericResponse<object?>
{
}
