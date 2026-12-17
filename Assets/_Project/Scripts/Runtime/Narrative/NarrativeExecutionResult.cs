namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 表示一次叙事执行操作是否成功
    /// </summary>
    public readonly struct NarrativeExecutionResult
    {
        //本次操作是否成功
        public bool IsSuccess { get; }
        //操作结束说明
        public string Message { get; }
        private NarrativeExecutionResult(bool isSuccess, string message)
        {
            IsSuccess = isSuccess;
            Message = message;
        }
        //创建成功结果
        public static NarrativeExecutionResult Success(string message = "")
        {
            return new NarrativeExecutionResult(true, message);
        }
        //创建失败结果
        public static NarrativeExecutionResult Failure(string message = "")
        {
            return new NarrativeExecutionResult(false, message);
        }
    }
}
