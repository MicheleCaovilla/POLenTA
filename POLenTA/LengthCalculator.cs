namespace POLenTA
{
    public enum ELengthCalculatorType
    {
        NumChar,
        FontBased
    }
    public interface ILengthCalculator
    {
        int GetLength(string text);
    }

    class NumCharLengthCalculator : ILengthCalculator
    {
        public int GetLength(string text)
        {
            return text.Length;
        }
    }
    class FontBasedLengthCalculator : ILengthCalculator
    {
        public int GetLength(string text)
        {
            return text.Length; // TODO
        }
    }
}
