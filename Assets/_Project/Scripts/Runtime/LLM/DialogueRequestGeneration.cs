namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 管理 AI 对话请求的有效代次。
    /// 新请求开始或当前请求失效时，代次都会递增。
    /// 旧代次不能再操作当前 UI。
    /// </summary>
    public sealed class DialogueRequestGeneration
    {
        private int _currentGeneration;

        /// <summary>
        /// 开始一个新请求，返回它对应的代次。
        /// </summary>
        public int BeginRequest()
        {
            unchecked
            {
                _currentGeneration++;
            }

            return _currentGeneration;
        }

        /// <summary>
        /// 使当前所有已分配的请求代次失效。
        /// </summary>
        public void Invalidate()
        {
            unchecked
            {
                _currentGeneration++;
            }
        }

        /// <summary>
        /// 判断指定请求代次是否仍然有效。
        /// </summary>
        public bool IsCurrent(int generation)
        {
            // 0 表示未分配过的代次，永远不是有效请求。
            return generation != 0 &&
                   generation == _currentGeneration;
        }
    }
}