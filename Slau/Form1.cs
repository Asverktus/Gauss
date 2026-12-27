using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClosedXML.Excel;

namespace Slau
{
  public partial class Form1 : Form
  {
    private DataGridView matrixGrid;

    private DataGridView gaussianGrid;
    private DataGridView jordanGrid;
    private DataGridView cramerGrid;

    private Label gaussianTimeLabel;
    private Label jordanTimeLabel;
    private Label cramerTimeLabel;

    private Label statusLabel;

    private NumericUpDown numericSize;

    private ToolStripMenuItem calculateMenuItem;
    private ToolStripMenuItem generateMenuItem;
    private ToolStripMenuItem clearMenuItem;
    private ToolStripMenuItem excelImportMenuItem;
    private ToolStripMenuItem googleImportMenuItem;

    private bool isCalculating;

    private static readonly HttpClient httpClient = new HttpClient();

    public Form1()
    {
      InitializeComponent();

      BuildInterface();
      RebuildMatrixGrid(3);
    }

    private void BuildInterface()
    {
      Text = "Решение систем линейных алгебраических уравнений";
      Width = 1100;
      Height = 750;
      MinimumSize = new Size(850, 600);
      StartPosition = FormStartPosition.CenterScreen;

      MenuStrip menu = new MenuStrip();

      ToolStripMenuItem actionsMenu =
          new ToolStripMenuItem("Действия");

      calculateMenuItem = new ToolStripMenuItem("Рассчитать");
      generateMenuItem = new ToolStripMenuItem("Сгенерировать данные");
      clearMenuItem = new ToolStripMenuItem("Очистить");
      excelImportMenuItem = new ToolStripMenuItem("Импорт из Excel");
      googleImportMenuItem =
          new ToolStripMenuItem("Импорт из Google Таблиц");

      calculateMenuItem.Click += async (_, _) => await CalculateAsync();
      generateMenuItem.Click += (_, _) => GenerateData();
      clearMenuItem.Click += (_, _) => ClearData();

      excelImportMenuItem.Click += (_, _) => ImportFromExcel();
      googleImportMenuItem.Click +=
          async (_, _) => await ImportFromGoogleAsync();

      actionsMenu.DropDownItems.Add(calculateMenuItem);
      actionsMenu.DropDownItems.Add(generateMenuItem);
      actionsMenu.DropDownItems.Add(new ToolStripSeparator());
      actionsMenu.DropDownItems.Add(excelImportMenuItem);
      actionsMenu.DropDownItems.Add(googleImportMenuItem);
      actionsMenu.DropDownItems.Add(new ToolStripSeparator());
      actionsMenu.DropDownItems.Add(clearMenuItem);

      menu.Items.Add(actionsMenu);

      TableLayoutPanel root = new TableLayoutPanel
      {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        RowCount = 3,
        Padding = new Padding(10)
      };

      root.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
      root.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
      root.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

      FlowLayoutPanel sizePanel = new FlowLayoutPanel
      {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = false,
        Padding = new Padding(5)
      };

      Label sizeLabel = new Label
      {
        Text = "Размер матрицы N:",
        AutoSize = true,
        Margin = new Padding(5, 8, 5, 0)
      };

      numericSize = new NumericUpDown
      {
        Minimum = 2,
        Maximum = 50,
        Value = 3,
        Width = 70,
        Margin = new Padding(5)
      };

      numericSize.ValueChanged += (_, _) =>
      {
        if (!isCalculating)
          RebuildMatrixGrid((int)numericSize.Value);
      };

      Label hintLabel = new Label
      {
        Text = "Введите коэффициенты системы A·X + B = 0",
        AutoSize = true,
        Margin = new Padding(20, 8, 5, 0)
      };

      sizePanel.Controls.Add(sizeLabel);
      sizePanel.Controls.Add(numericSize);
      sizePanel.Controls.Add(hintLabel);

      GroupBox inputGroup = new GroupBox
      {
        Text = "Исходная система",
        Dock = DockStyle.Fill,
        Padding = new Padding(8)
      };

      matrixGrid = new DataGridView
      {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        RowHeadersWidth = 100,
        AutoSizeColumnsMode =
              DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.CellSelect,
        MultiSelect = false,
        BackgroundColor = Color.White
      };

      inputGroup.Controls.Add(matrixGrid);

      TabControl resultTabs = new TabControl
      {
        Dock = DockStyle.Fill
      };

      gaussianGrid = CreateResultGrid();
      jordanGrid = CreateResultGrid();
      cramerGrid = CreateResultGrid();

      TabPage gaussianPage = CreateResultPage(
          "Метод Гаусса",
          gaussianGrid,
          out gaussianTimeLabel);

      TabPage jordanPage = CreateResultPage(
          "Метод Гаусса — Жордана",
          jordanGrid,
          out jordanTimeLabel);

      TabPage cramerPage = CreateResultPage(
          "Метод Крамера",
          cramerGrid,
          out cramerTimeLabel);

      resultTabs.TabPages.Add(gaussianPage);
      resultTabs.TabPages.Add(jordanPage);
      resultTabs.TabPages.Add(cramerPage);

      StatusStrip statusStrip = new StatusStrip();

      statusLabel = new Label
      {
        Text = "Готово к работе.",
        AutoSize = true
      };

      ToolStripStatusLabel statusText =
          new ToolStripStatusLabel
          {
            Text = "Готово к работе."
          };

      statusStrip.Items.Add(statusText);
      statusLabel.Tag = statusText;

      root.Controls.Add(sizePanel, 0, 0);
      root.Controls.Add(inputGroup, 0, 1);
      root.Controls.Add(resultTabs, 0, 2);

      Controls.Add(root);
      Controls.Add(statusStrip);
      Controls.Add(menu);

      MainMenuStrip = menu;
    }

    private DataGridView CreateResultGrid()
    {
      DataGridView grid = new DataGridView
      {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        ReadOnly = true,
        AutoSizeColumnsMode =
              DataGridViewAutoSizeColumnsMode.Fill,
        RowHeadersVisible = false,
        BackgroundColor = Color.White
      };

      grid.Columns.Add("Variable", "Переменная");
      grid.Columns.Add("Value", "Значение");

      return grid;
    }

    private TabPage CreateResultPage(
        string title,
        DataGridView grid,
        out Label timeLabel)
    {
      TabPage page = new TabPage(title);

      timeLabel = new Label
      {
        Dock = DockStyle.Top,
        Height = 35,
        Text = "Время выполнения: —",
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(8, 0, 0, 0)
      };

      page.Controls.Add(grid);
      page.Controls.Add(timeLabel);

      return page;
    }

    private void RebuildMatrixGrid(int n)
    {
      double[,] oldMatrix = new double[0, 0];
      double[] oldB = Array.Empty<double>();

      int oldN = matrixGrid.Rows.Count;

      if (oldN > 0)
      {
        oldMatrix = new double[oldN, oldN];
        oldB = new double[oldN];

        for (int i = 0; i < oldN; i++)
        {
          for (int j = 0; j < oldN; j++)
          {
            double.TryParse(
                Convert.ToString(
                    matrixGrid.Rows[i].Cells[j].Value),
                out oldMatrix[i, j]);
          }

          double.TryParse(
              Convert.ToString(
                  matrixGrid.Rows[i].Cells[oldN].Value),
              out oldB[i]);
        }
      }

      matrixGrid.Columns.Clear();
      matrixGrid.Rows.Clear();

      for (int j = 0; j < n; j++)
        matrixGrid.Columns.Add($"A{j}", $"X{j + 1}");

      matrixGrid.Columns.Add("B", "B");

      for (int i = 0; i < n; i++)
      {
        matrixGrid.Rows.Add();

        matrixGrid.Rows[i].HeaderCell.Value =
            $"Уравнение {i + 1}";

        for (int j = 0; j < n; j++)
        {
          string value = "0";

          if (i < oldN && j < oldN)
          {
            value = oldMatrix[i, j].ToString(
                CultureInfo.CurrentCulture);
          }

          matrixGrid.Rows[i].Cells[j].Value = value;
        }

        string bValue = "0";

        if (i < oldN)
        {
          bValue = oldB[i].ToString(
              CultureInfo.CurrentCulture);
        }

        matrixGrid.Rows[i].Cells[n].Value = bValue;
      }
    }

    // -------------------------------------------------
    // ИМПОРТ ИЗ EXCEL
    // -------------------------------------------------

    private void ImportFromExcel()
    {
      if (isCalculating)
        return;

      using OpenFileDialog dialog = new OpenFileDialog
      {
        Title = "Выберите файл Excel",
        Filter = "Файлы Excel (*.xlsx)|*.xlsx",
        FilterIndex = 1,
        Multiselect = false
      };

      if (dialog.ShowDialog() != DialogResult.OK)
        return;

      try
      {
        List<List<string>> data = new List<List<string>>();

        using XLWorkbook workbook =
            new XLWorkbook(dialog.FileName);

        IXLWorksheet worksheet = workbook.Worksheet(1);

        IXLRange usedRange = worksheet.RangeUsed();

        if (usedRange == null)
        {
          MessageBox.Show(
              "Выбранный лист Excel пуст.",
              "Импорт Excel",
              MessageBoxButtons.OK,
              MessageBoxIcon.Warning);

          return;
        }

        int firstRow = usedRange.RangeAddress.FirstAddress.RowNumber;
        int lastRow = usedRange.RangeAddress.LastAddress.RowNumber;

        int firstColumn =
            usedRange.RangeAddress.FirstAddress.ColumnNumber;

        int lastColumn =
            usedRange.RangeAddress.LastAddress.ColumnNumber;

        for (int row = firstRow; row <= lastRow; row++)
        {
          List<string> values = new List<string>();

          for (int column = firstColumn;
               column <= lastColumn;
               column++)
          {
            values.Add(
                worksheet.Cell(row, column).GetFormattedString());
          }

          data.Add(values);
        }

        LoadImportedData(data, "Excel");
      }
      catch (Exception ex)
      {
        MessageBox.Show(
            "Не удалось импортировать файл Excel.\n\n" + ex.Message,
            "Ошибка импорта",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
      }
    }

    // -------------------------------------------------
    // ИМПОРТ ИЗ GOOGLE ТАБЛИЦ
    // -------------------------------------------------

    private async Task ImportFromGoogleAsync()
    {
      if (isCalculating)
        return;

      string link = ShowLinkDialog();

      if (string.IsNullOrWhiteSpace(link))
        return;

      try
      {
        if (!Uri.TryCreate(link, UriKind.Absolute, out Uri uri))
        {
          MessageBox.Show(
              "Введена некорректная ссылка.",
              "Ошибка",
              MessageBoxButtons.OK,
              MessageBoxIcon.Warning);

          return;
        }

        Match idMatch = Regex.Match(
            uri.AbsoluteUri,
            @"/spreadsheets/d/([a-zA-Z0-9_-]+)");

        if (!idMatch.Success)
        {
          MessageBox.Show(
              "Не удалось определить ID Google Таблицы.\n" +
              "Проверьте ссылку.",
              "Ошибка",
              MessageBoxButtons.OK,
              MessageBoxIcon.Warning);

          return;
        }

        string spreadsheetId = idMatch.Groups[1].Value;

        Match gidMatch = Regex.Match(
            uri.AbsoluteUri,
            @"(?:[?&#])gid=(\d+)");

        string gid = gidMatch.Success
            ? gidMatch.Groups[1].Value
            : "0";

        string downloadUrl =
            $"https://docs.google.com/spreadsheets/d/" +
            $"{spreadsheetId}/gviz/tq?tqx=out:csv&gid={gid}";

        SetStatus("Загрузка данных из Google Таблиц...");

        string csv = await httpClient.GetStringAsync(downloadUrl);

        List<List<string>> data = ParseCsv(csv);

        LoadImportedData(data, "Google Таблиц");
      }
      catch (Exception ex)
      {
        MessageBox.Show(
            "Не удалось загрузить Google Таблицу.\n\n" +
            "Проверьте ссылку и доступ к таблице.\n" +
            "Доступ должен быть открыт для пользователей, " +
            "у которых есть ссылка.\n\n" +
            ex.Message,
            "Ошибка импорта",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);

        SetStatus("Ошибка загрузки Google Таблицы.");
      }
    }

    private string ShowLinkDialog()
    {
      using Form dialog = new Form
      {
        Text = "Импорт из Google Таблиц",
        Width = 520,
        Height = 160,
        FormBorderStyle = FormBorderStyle.FixedDialog,
        StartPosition = FormStartPosition.CenterParent,
        MaximizeBox = false,
        MinimizeBox = false
      };

      Label label = new Label
      {
        Text = "Введите ссылку на Google Таблицу:",
        Left = 15,
        Top = 15,
        AutoSize = true
      };

      TextBox linkBox = new TextBox
      {
        Left = 15,
        Top = 40,
        Width = 475
      };

      Button okButton = new Button
      {
        Text = "Импортировать",
        Left = 265,
        Top = 75,
        Width = 120,
        DialogResult = DialogResult.OK
      };

      Button cancelButton = new Button
      {
        Text = "Отмена",
        Left = 395,
        Top = 75,
        Width = 95,
        DialogResult = DialogResult.Cancel
      };

      dialog.Controls.Add(label);
      dialog.Controls.Add(linkBox);
      dialog.Controls.Add(okButton);
      dialog.Controls.Add(cancelButton);

      dialog.AcceptButton = okButton;
      dialog.CancelButton = cancelButton;

      return dialog.ShowDialog(this) == DialogResult.OK
          ? linkBox.Text.Trim()
          : null;
    }

    // -------------------------------------------------
    // ОБРАБОТКА CSV
    // -------------------------------------------------

    private List<List<string>> ParseCsv(string csv)
    {
      List<List<string>> rows = new List<List<string>>();
      List<string> currentRow = new List<string>();
      StringBuilder field = new StringBuilder();

      bool insideQuotes = false;

      for (int i = 0; i < csv.Length; i++)
      {
        char c = csv[i];

        if (c == '"')
        {
          if (insideQuotes &&
              i + 1 < csv.Length &&
              csv[i + 1] == '"')
          {
            field.Append('"');
            i++;
          }
          else
          {
            insideQuotes = !insideQuotes;
          }
        }
        else if (c == ',' && !insideQuotes)
        {
          currentRow.Add(field.ToString());
          field.Clear();
        }
        else if ((c == '\n' || c == '\r') && !insideQuotes)
        {
          if (c == '\r' &&
              i + 1 < csv.Length &&
              csv[i + 1] == '\n')
          {
            i++;
          }

          currentRow.Add(field.ToString());
          field.Clear();

          rows.Add(currentRow);
          currentRow = new List<string>();
        }
        else
        {
          field.Append(c);
        }
      }

      if (field.Length > 0 || currentRow.Count > 0)
      {
        currentRow.Add(field.ToString());
        rows.Add(currentRow);
      }

      // Убираем пустые строки в конце файла.
      while (rows.Count > 0 &&
             rows[rows.Count - 1].TrueForAll(
                 string.IsNullOrWhiteSpace))
      {
        rows.RemoveAt(rows.Count - 1);
      }

      return rows;
    }

    // -------------------------------------------------
    // ЗАГРУЗКА ИМПОРТИРОВАННЫХ ДАННЫХ
    // -------------------------------------------------

    private void LoadImportedData(
        List<List<string>> data,
        string sourceName)
    {
      if (data == null || data.Count < 2 || data.Count > 50)
      {
        MessageBox.Show(
            "Количество строк должно быть от 2 до 50.",
            "Ошибка импорта",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);

        return;
      }

      int n = data.Count;

      foreach (List<string> row in data)
      {
        if (row.Count < n + 1)
        {
          MessageBox.Show(
              $"Для системы размера {n} необходимо " +
              $"минимум {n + 1} столбцов.\n" +
              "Первые N столбцов содержат матрицу A, " +
              "последний — вектор B.",
              "Неверный формат таблицы",
              MessageBoxButtons.OK,
              MessageBoxIcon.Warning);

          return;
        }
      }

      numericSize.Value = n;

      // Пересоздаём таблицу нужного размера.
      RebuildMatrixGrid(n);

      for (int i = 0; i < n; i++)
      {
        for (int j = 0; j <= n; j++)
        {
          string text = data[i][j]?.Trim() ?? "";

          double value = 0;

          if (!TryParseImportedNumber(text, out value))
            value = 0;

          matrixGrid.Rows[i].Cells[j].Value =
              value.ToString(CultureInfo.CurrentCulture);
        }
      }

      ClearResults();

      SetStatus($"Данные успешно импортированы из {sourceName}.");

      MessageBox.Show(
          $"Данные успешно загружены.\nРазмер системы: {n} ? {n}.\n\n" +
          "Пустые и некорректные значения заменены на 0.",
          "Импорт завершён",
          MessageBoxButtons.OK,
          MessageBoxIcon.Information);
    }

    private bool TryParseImportedNumber(
        string text,
        out double value)
    {
      value = 0;

      if (string.IsNullOrWhiteSpace(text))
        return false;

      bool parsed =
          double.TryParse(
              text,
              NumberStyles.Float,
              CultureInfo.CurrentCulture,
              out value)
          ||
          double.TryParse(
              text,
              NumberStyles.Float,
              CultureInfo.InvariantCulture,
              out value);

      return parsed && double.IsFinite(value);
    }

    // -------------------------------------------------
    // ГЕНЕРАЦИЯ ДАННЫХ
    // -------------------------------------------------

    private void GenerateData()
    {
      if (isCalculating)
        return;

      int n = (int)numericSize.Value;

      Random random = Random.Shared;

      for (int i = 0; i < n; i++)
      {
        int sum = 0;

        for (int j = 0; j < n; j++)
        {
          if (i == j)
            continue;

          int value = random.Next(-5, 6);

          matrixGrid.Rows[i].Cells[j].Value = value;
          sum += Math.Abs(value);
        }

        int diagonal = sum + random.Next(1, 6);

        if (random.Next(0, 2) == 0)
          diagonal = -diagonal;

        matrixGrid.Rows[i].Cells[i].Value = diagonal;

        matrixGrid.Rows[i].Cells[n].Value =
            random.Next(-10, 11);
      }

      ClearResults();

      SetStatus("Случайные данные успешно сгенерированы.");
    }

    private void ClearData()
    {
      if (isCalculating)
        return;

      int n = (int)numericSize.Value;

      for (int i = 0; i < n; i++)
      {
        for (int j = 0; j <= n; j++)
          matrixGrid.Rows[i].Cells[j].Value = "0";
      }

      ClearResults();

      SetStatus("Данные очищены.");
    }

    private void ClearResults()
    {
      gaussianGrid.Rows.Clear();
      jordanGrid.Rows.Clear();
      cramerGrid.Rows.Clear();

      gaussianTimeLabel.Text = "Время выполнения: —";
      jordanTimeLabel.Text = "Время выполнения: —";
      cramerTimeLabel.Text = "Время выполнения: —";
    }

    // -------------------------------------------------
    // ЧТЕНИЕ ИСХОДНОЙ СИСТЕМЫ
    // -------------------------------------------------

    private bool TryReadInput(
        out double[,] matrix,
        out double[] b)
    {
      if (!matrixGrid.EndEdit())
      {
        matrix = null;
        b = null;
        return false;
      }

      int n = (int)numericSize.Value;

      matrix = new double[n, n];
      b = new double[n];

      for (int i = 0; i < n; i++)
      {
        for (int j = 0; j <= n; j++)
        {
          string text = Convert.ToString(
              matrixGrid.Rows[i].Cells[j].Value)?.Trim() ?? "";

          if (string.IsNullOrWhiteSpace(text))
          {
            MessageBox.Show(
                $"Ячейка ({i + 1}, {j + 1}) не заполнена.",
                "Ошибка ввода",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return false;
          }

          bool parsed =
              double.TryParse(
                  text,
                  NumberStyles.Float,
                  CultureInfo.CurrentCulture,
                  out double value)
              ||
              double.TryParse(
                  text,
                  NumberStyles.Float,
                  CultureInfo.InvariantCulture,
                  out value);

          if (!parsed || !double.IsFinite(value))
          {
            MessageBox.Show(
                $"Некорректное значение в строке {i + 1}, " +
                $"столбце {j + 1}.",
                "Ошибка ввода",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return false;
          }

          if (j == n)
            b[i] = -value;
          else
            matrix[i, j] = value;
        }
      }

      return true;
    }

    // -------------------------------------------------
    // РАСЧЁТ
    // -------------------------------------------------

    private async Task CalculateAsync()
    {
      if (isCalculating)
        return;

      if (!TryReadInput(out double[,] matrix, out double[] b))
        return;

      ClearResults();

      isCalculating = true;
      SetInterfaceEnabled(false);

      SetStatus("Выполняются вычисления...");

      try
      {
        Task<SolverExecution> gaussianTask = ExecuteSolverAsync(
            "Метод Гаусса",
            GaussianSolver.Solve,
            matrix,
            b);

        Task<SolverExecution> jordanTask = ExecuteSolverAsync(
            "Метод Гаусса — Жордана",
            GaussJordanSolver.Solve,
            matrix,
            b);

        Task<SolverExecution> cramerTask = ExecuteSolverAsync(
            "Метод Крамера",
            CramerSolver.Solve,
            matrix,
            b);

        SolverExecution[] results = await Task.WhenAll(
            gaussianTask,
            jordanTask,
            cramerTask);

        DisplayResult(
            results[0],
            gaussianGrid,
            gaussianTimeLabel);

        DisplayResult(
            results[1],
            jordanGrid,
            jordanTimeLabel);

        DisplayResult(
            results[2],
            cramerGrid,
            cramerTimeLabel);

        SetStatus("Вычисления завершены.");
      }
      catch (Exception ex)
      {
        MessageBox.Show(
            "Произошла ошибка при вычислениях.\n\n" + ex.Message,
            "Ошибка",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
      }
      finally
      {
        isCalculating = false;
        SetInterfaceEnabled(true);
      }
    }

    private async Task<SolverExecution> ExecuteSolverAsync(
        string name,
        Func<double[,], double[], double[]> solver,
        double[,] matrix,
        double[] b)
    {
      return await Task.Run(() =>
      {
        Stopwatch stopwatch = Stopwatch.StartNew();

        try
        {
          double[] result = solver(matrix, b);

          stopwatch.Stop();

          return new SolverExecution
          {
            Name = name,
            Result = result,
            ElapsedMilliseconds =
                  stopwatch.Elapsed.TotalMilliseconds
          };
        }
        catch (Exception ex)
        {
          stopwatch.Stop();

          return new SolverExecution
          {
            Name = name,
            Error = ex.Message,
            ElapsedMilliseconds =
                  stopwatch.Elapsed.TotalMilliseconds
          };
        }
      });
    }

    private void DisplayResult(
        SolverExecution execution,
        DataGridView grid,
        Label timeLabel)
    {
      grid.Rows.Clear();

      timeLabel.Text =
          $"Время выполнения: {execution.ElapsedMilliseconds:F4} мс";

      if (execution.Error != null)
      {
        grid.Rows.Add("Ошибка", execution.Error);
        return;
      }

      for (int i = 0; i < execution.Result.Length; i++)
      {
        grid.Rows.Add(
            $"X{i + 1}",
            execution.Result[i].ToString(
                "G12",
                CultureInfo.CurrentCulture));
      }
    }

    // -------------------------------------------------
    // СЛУЖЕБНЫЕ МЕТОДЫ
    // -------------------------------------------------

    private void SetInterfaceEnabled(bool enabled)
    {
      matrixGrid.Enabled = enabled;
      numericSize.Enabled = enabled;

      calculateMenuItem.Enabled = enabled;
      generateMenuItem.Enabled = enabled;
      clearMenuItem.Enabled = enabled;
      excelImportMenuItem.Enabled = enabled;
      googleImportMenuItem.Enabled = enabled;
    }

    private void SetStatus(string message)
    {
      if (statusLabel.Tag is ToolStripStatusLabel status)
        status.Text = message;
    }

    private sealed class SolverExecution
    {
      public string Name { get; set; } = "";

      public double[] Result { get; set; } =
          Array.Empty<double>();

      public string Error { get; set; }

      public double ElapsedMilliseconds { get; set; }
    }
  }
}