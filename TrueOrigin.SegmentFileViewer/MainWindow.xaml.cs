using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace CsvViewer
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void OpenCsvButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Segment files (*.bin)"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                FilePathTextBlock.Text = openFileDialog.FileName;
                var table = LoadCsv(openFileDialog.FileName);
                CsvDataGrid.ItemsSource = table.DefaultView;
            }
        }

        private DataTable LoadCsv(string path)
        {
            var dt = new DataTable();
            using var reader = new StreamReader(path);

            string? headerLine = reader.ReadLine();
            if (headerLine == null) return dt;

            string[] headers = headerLine.Split(',');
            foreach (var header in headers)
                dt.Columns.Add(header);

            int rowCount = 0;
            while (!reader.EndOfStream && rowCount < 100)
            {
                string? line = reader.ReadLine();
                if (line == null) break;

                string[] values = line.Split(',');
                dt.Rows.Add(values);
                rowCount++;
            }

            return dt;
        }
    }
}
