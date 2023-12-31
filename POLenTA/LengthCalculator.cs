namespace POLenTA
{
    public interface ILengthCalculator
    {
        int GetLength(string text);
    }

    class BaseLengthCalculator : ILengthCalculator
    {
        public int GetLength(string text)
        {
            return text.Length;
        }
    }
    class FontLengthCalculator : ILengthCalculator
    {
        public int GetLength(string text)
        {
            return text.Length; // TODO
        }
    }
}
