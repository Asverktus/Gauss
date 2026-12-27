namespace Slau
{
  public static class CramerSolver
  {
    public static double[] Solve(double[,] matrix, double[] b)
    {
      int n = b.Length;

      double detA = Determinant(matrix);

      if (detA == 0 || !double.IsFinite(detA))
        throw new InvalidOperationException(
            "Определитель матрицы равен нулю. Единственного решения нет.");

      double[] x = new double[n];

      for (int col = 0; col < n; col++)
      {
        double[,] temp = (double[,])matrix.Clone();

        for (int row = 0; row < n; row++)
          temp[row, col] = b[row];

        double detTemp = Determinant(temp);

        x[col] = detTemp / detA;

        if (!double.IsFinite(x[col]))
          throw new InvalidOperationException(
              "При вычислении получено слишком большое значение.");
      }

      return x;
    }

    private static double Determinant(double[,] matrix)
    {
      int n = matrix.GetLength(0);

      double[,] a = (double[,])matrix.Clone();

      double max = 0;

      for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
          max = Math.Max(max, Math.Abs(a[i, j]));

      if (max == 0)
        return 0;

      double eps = max * 1e-12;
      double determinant = 1;

      for (int k = 0; k < n; k++)
      {
        int pivotRow = k;

        for (int i = k + 1; i < n; i++)
        {
          if (Math.Abs(a[i, k]) > Math.Abs(a[pivotRow, k]))
            pivotRow = i;
        }

        if (Math.Abs(a[pivotRow, k]) < eps)
          return 0;

        if (pivotRow != k)
        {
          for (int j = 0; j < n; j++)
            (a[k, j], a[pivotRow, j]) =
                (a[pivotRow, j], a[k, j]);

          determinant *= -1;
        }

        double pivot = a[k, k];
        determinant *= pivot;

        for (int i = k + 1; i < n; i++)
        {
          double factor = a[i, k] / pivot;

          for (int j = k + 1; j < n; j++)
            a[i, j] -= factor * a[k, j];
        }
      }

      return determinant;
    }
  }
}