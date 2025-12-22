namespace E_CommerceApplication.WebApi.Responses;

public class ApiResponse<T>
{
    public string ResponseMessage { get; set; }

    public T? ResponseBody { get; set; }

    public bool IsSuccessful { get; set; }

    public string ResponseTime { get; set; }
    
    public List<string> ValidationErrors { get; set; } = [];

    private ApiResponse(bool isSuccessful, string responseMessage, List<string> validationErrors, string responseTime)
    {
        IsSuccessful = isSuccessful;

        ResponseMessage = responseMessage;
        
        ValidationErrors = validationErrors;

        ResponseTime = responseTime;
    }
    
    private ApiResponse(bool isSuccessful, string responseMessage, string responseTime)
    {
        IsSuccessful = isSuccessful;

        ResponseMessage = responseMessage;

        ResponseTime = responseTime;
    }

    private ApiResponse(bool isSuccessful, string responseMessage, T responseBody, string responseTime)
    {
        ResponseMessage = responseMessage;

        IsSuccessful = isSuccessful;

        ResponseBody = responseBody;

        ResponseTime = responseTime;
    }

    public static ApiResponse<T> Success(string message, T data, string responseTime)
    {
        return new ApiResponse<T>(true, message, data, responseTime);
    }

    public static ApiResponse<T> Success(string message, string responseTime)
    {
        return new ApiResponse<T>(true, message, responseTime);
    }

    public static ApiResponse<T> Error(string message, List<string> validationErrors, string responseTime)
    {
        return new ApiResponse<T>(false, message, validationErrors, responseTime);
    }
}