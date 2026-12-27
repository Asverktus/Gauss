namespace Slau
{
  public static class GaussJordanSolver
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

        // Нормализация главной строки
        double pivot = a[k, k];

        for (int j = 0; j < n; j++)
          a[k, j] /= pivot;

        rhs[k] /= pivot;

        // Обнуление остальных элементов столбца
        for (int i = 0; i < n; i++)
        {
          if (i == k)
            continue;

          double factor = a[i, k];

          for (int j = 0; j < n; j++)
            a[i, j] -= factor * a[k, j];

          rhs[i] -= factor * rhs[k];
        }
      }

      return rhs;
    }
  }
}