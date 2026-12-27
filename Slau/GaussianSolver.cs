namespace Slau
{
  public static class GaussianSolver
  {
    public static double[] Solve(double[,] matrix, double[] b)
    {
      int n = b.Length;

      double[,] a = (double[,])matrix.Clone();
      double[] rhs = (double[])b.Clone();

      double max = 0;

      for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
          max = Math.Max(max, Math.Abs(a[i, j]));

      if (max == 0)
        throw new InvalidOperationException("Матрица нулевая.");

      double eps = max * 1e-12;

      // Прямой ход
      for (int k = 0; k < n; k++)
      {
        int pivotRow = k;

        for (int i = k + 1; i < n; i++)
        {
          if (Math.Abs(a[i, k]) > Math.Abs(a[pivotRow, k]))
            pivotRow = i;
        }

        if (Math.Abs(a[pivotRow, k]) < eps)
          throw new InvalidOperationException(
              "Матрица вырождена. Единственного решения нет.");

        // Перестановка строк
        if (pivotRow != k)
        {
          for (int j = 0; j < n; j++)
            (a[k, j], a[pivotRow, j]) = (a[pivotRow, j], a[k, j]);

          (rhs[k], rhs[pivotRow]) = (rhs[pivotRow], rhs[k]);
        }

        // Обнуление элементов под главным элементом
        for (int i = k + 1; i < n; i++)
        {
          double factor = a[i, k] / a[k, k];

          for (int j = k; j < n; j++)
            a[i, j] -= factor * a[k, j];

          rhs[i] -= factor * rhs[k];
        }
      }

      // Обратный ход
      double[] x = new double[n];

      for (int i = n - 1; i >= 0; i--)
      {
        double sum = rhs[i];

        for (int j = i + 1; j < n; j++)
          sum -= a[i, j] * x[j];

        x[i] = sum / a[i, i];
      }

      return x;
    }
  }
}