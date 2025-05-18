using Microsoft.Win32;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TrueOrigin.Core.DataStore.Serialization;

namespace CsvViewer
{
    public partial class MainWindow : Window
    {
        private const int SEGMENT_FILE_RECORD_SIZE = MetricBucketBuffer.TOTAL_SIZE;
        private const int SEGMENT_FILE_HEADER_SIZE = SegmentFileHeaderV1.HEADER_SIZE;
        private const int SEGMENT_FILE_RECORDS_START = SEGMENT_FILE_HEADER_SIZE;
        private const int PAGE_SIZE = 100;
        private string filePath = @"D:\TrueOrigin\Store\bucket_1m\TestNS\Metrics_Client\20250506.bin";

        private bool isScrollSyncing = false;
        private bool scrollSynced = false;
        private int currentPageStart = 0;

        public MainWindow()
        {
            InitializeComponent();

            DataGrid.Loaded += OnDataGridLoaded;
            DataByteGrid.Loaded += OnDataGridLoaded;
        }

        private void OpenCsvButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Segment files (*.bin)|*.bin",
                InitialDirectory = @"D:\TrueOrigin\"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                filePath = openFileDialog.FileName;
                FilePathTextBlock.Text = filePath;
                ReadSegmentFile();
            }
        }

        public void LoadFile(string filePath)
        {
            this.filePath = filePath;
            FilePathTextBlock.Text = filePath;
            ReadSegmentFile();
        }

        private (DataTable, DataTable, DataTable) LoadSegmentFile(string path)
        {
            var headerTable = new DataTable();
            var headerByteTable = new DataTable();
            var headerBytePaddingTable = new DataTable();
            headerTable.Columns.Add("Version");
            headerTable.Columns.Add("Is Committed");
            headerTable.Columns.Add("Is Sealed");
            headerTable.Columns.Add("Reserved");
            headerTable.Columns.Add("RecordSize");
            headerTable.Columns.Add("Last Bucket Start");
            headerTable.Columns.Add("Last Bucket Offset");
            headerTable.Columns.Add("Records in last bucket");
            headerBytePaddingTable.Columns.Add("Header terminator");
            headerBytePaddingTable.Columns.Add("Padding 1");
            headerBytePaddingTable.Columns.Add("Padding 2");
            headerByteTable.Columns.Add("Version", typeof(string));
            headerByteTable.Columns.Add("Is Committed", typeof(string));
            headerByteTable.Columns.Add("Is Sealed", typeof(string));
            headerByteTable.Columns.Add("Reserved", typeof(string));
            headerByteTable.Columns.Add("RecordSize", typeof(string));
            headerByteTable.Columns.Add("Last Bucket Start", typeof(string));
            headerByteTable.Columns.Add("Last Bucket Offset", typeof(string));
            headerByteTable.Columns.Add("Records in last bucket", typeof(string));
            //headerByteTable.Columns.Add("Header terminator", typeof(string));
            //headerByteTable.Columns.Add("Padding 1", typeof(string));
            //headerByteTable.Columns.Add("Padding 2", typeof(string));

            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var buffer = new byte[SEGMENT_FILE_HEADER_SIZE];
                var readCount = fileStream.Read(buffer, 0, buffer.Length);
                var headerValues = new List<object>();
                var headerByteValues = new List<string>();
                var headerBytePaddingValues = new List<string>();
                var garbage = new List<object>();
                var offset = 0;
                offset = ReadByte(buffer, offset, readCount, headerValues, headerByteValues); // Version
                offset = ReadByte(buffer, offset, readCount, headerValues, headerByteValues); // IsCommitted
                offset = ReadByte(buffer, offset, readCount, headerValues, headerByteValues); // IsSealed
                offset = ReadByte(buffer, offset, readCount, headerValues, headerByteValues); // Reserved
                offset = ReadInt(buffer, offset, readCount, headerValues, headerByteValues); // Record Size
                offset = ReadDateTime(buffer, offset, readCount, headerValues, headerByteValues); // Last bucket start
                offset = ReadInt(buffer, offset, readCount, headerValues, headerByteValues); // Last bucket offset
                offset = ReadInt(buffer, offset, readCount, headerValues, headerByteValues); // Number of records in last bucket

                offset = ReadLong(buffer, offset, readCount, garbage, headerBytePaddingValues); // Header terminator
                offset = ReadLong(buffer, offset, readCount, garbage, headerBytePaddingValues); // Padding
                offset = ReadLong(buffer, offset, readCount, garbage, headerBytePaddingValues); // Padding

                headerTable.Rows.Add(headerValues.ToArray());
                headerByteTable.Rows.Add(headerByteValues.ToArray());
                headerBytePaddingTable.Rows.Add(headerBytePaddingValues.ToArray());

                return (headerTable, headerByteTable, headerBytePaddingTable);
            }
        }

        public (DataTable, DataTable) LoadSegmentFileData(string filePath)
        {
            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var dataTable = new DataTable();
                var dataByteTable = new DataTable();
                dataTable.Columns.Add("UTC Timestamp");
                dataTable.Columns.Add("Metric def ID");
                dataTable.Columns.Add("Min");
                dataTable.Columns.Add("Max");
                dataTable.Columns.Add("Sum");
                dataTable.Columns.Add("Count");

                dataByteTable.Columns.Add("Offset", typeof(string));
                dataByteTable.Columns.Add("Timestamp", typeof(string));
                dataByteTable.Columns.Add("Metric def ID", typeof(string));
                dataByteTable.Columns.Add("Min", typeof(string));
                dataByteTable.Columns.Add("Max", typeof(string));
                dataByteTable.Columns.Add("Sum", typeof(string));
                dataByteTable.Columns.Add("Count", typeof(string));

                fileStream.Seek(SEGMENT_FILE_RECORDS_START + currentPageStart * SEGMENT_FILE_RECORD_SIZE, SeekOrigin.Begin);
                if (fileStream.Position < fileStream.Length)
                {
                    var dataValues = new List<object>();
                    var dataByteValues = new List<string>();
                    var dataBuffer = new byte[SEGMENT_FILE_RECORD_SIZE];
                    while (fileStream.Position < fileStream.Length && dataTable.Rows.Count < PAGE_SIZE)
                    {
                        dataValues.Clear();
                        dataByteValues.Clear();
                        dataByteValues.Add(fileStream.Position.ToString());

                        var readCount = fileStream.Read(dataBuffer, 0, dataBuffer.Length);
                        var offset = 0;
                        offset = ReadDateTime(dataBuffer, offset, readCount, dataValues, dataByteValues); // Timestamp
                        offset = ReadLong(dataBuffer, offset, readCount, dataValues, dataByteValues); // Metric Def ID
                        offset = ReadLong(dataBuffer, offset, readCount, dataValues, dataByteValues); // Min
                        offset = ReadLong(dataBuffer, offset, readCount, dataValues, dataByteValues); // Max
                        offset = ReadLong(dataBuffer, offset, readCount, dataValues, dataByteValues); // Sum
                        offset = ReadLong(dataBuffer, offset, readCount, dataValues, dataByteValues); // Count

                        dataTable.Rows.Add(dataValues.ToArray());
                        dataByteTable.Rows.Add(dataByteValues.ToArray());
                    }
                }

                PageNumberTextBlock.Text = $"{currentPageStart} - {currentPageStart + dataTable.Rows.Count}";

                return (dataTable, dataByteTable);
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            ReadSegmentFile();
        }

        private void ReadSegmentFile()
        {
            try
            {
                (var headerTable, var headerByteTable, var headerBytePaddingTable) = LoadSegmentFile(filePath);
                (var dataTable, var dataByteTable) = LoadSegmentFileData(filePath);
                HeaderGrid.ItemsSource = headerTable.DefaultView;
                HeaderByteGrid.ItemsSource = headerByteTable.DefaultView;
                HeaderBytePaddingGrid.ItemsSource = headerBytePaddingTable.DefaultView;
                DataGrid.ItemsSource = dataTable.DefaultView;
                DataByteGrid.ItemsSource = dataByteTable.DefaultView;
            }
            catch(Exception ex){
                MessageBox.Show(ex.Message, "Unhandled Exception", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int ReadByte(byte[] buffer, int offset, int readCount, List<object> values, List<string> byteValues)
        {
            if (offset + 1 > readCount)
            {
                values.Add("N/A");
                byteValues.Add("N/A");
            }
            else
            {
                byteValues.Add(BitConverter.ToString(buffer, offset, 1).Replace("-", " "));
                values.Add(buffer[offset]);
            }

            return offset + 1;
        }

        private int ReadInt(byte[] buffer, int offset, int readCount, List<object> values, List<string> byteValues)
        {
            if (offset + 4 > readCount)
            {
                values.Add("N/A");
                byteValues.Add("N/A");
            }
            else
            {
                byteValues.Add(BitConverter.ToString(buffer, offset, 4).Replace("-", " "));
                values.Add(BinaryPrimitives.ReadInt32BigEndian(buffer.AsSpan(offset, 4)));
            }

            return offset + 4;
        }

        private int ReadLong(byte[] buffer, int offset, int readCount, List<object> values, List<string> byteValues)
        {
            if (offset + 8 > readCount)
            {
                values.Add("N/A");
                byteValues.Add("N/A");
            }
            else
            {
                byteValues.Add(BitConverter.ToString(buffer, offset, 8).Replace("-", " "));
                values.Add(BinaryPrimitives.ReadInt64BigEndian(buffer.AsSpan(offset, 8)));
            }

            return offset + 8;
        }

        private int ReadDateTime(byte[] buffer, int offset, int readCount, List<object> values, List<string> byteValues)
        {
            if (offset + 8 > readCount)
            {
                values.Add("N/A");
                byteValues.Add("N/A");
            }
            else
            {
                byteValues.Add(BitConverter.ToString(buffer, offset, 8).Replace("-", " "));
                var ticks = BinaryPrimitives.ReadInt64BigEndian(buffer.AsSpan(offset, 8));
                values.Add(new DateTime(ticks, DateTimeKind.Utc));
            }

            return offset + 8;
        }

        private void PreviousPaheButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentPageStart >= PAGE_SIZE)
            {
                currentPageStart -= PAGE_SIZE;
                ReadSegmentFile();
            }
        }

        private void NextPageButton_Click(object sender, RoutedEventArgs e)
        {
            currentPageStart += PAGE_SIZE;
            ReadSegmentFile();
        }

        private void SynchronizeDataGridScroll()
        {
            ScrollViewer? scrollViewer1 = GetScrollViewer(DataGrid);
            ScrollViewer? scrollViewer2 = GetScrollViewer(DataByteGrid);

            if (scrollViewer1 != null && scrollViewer2 != null)
            {
                scrollViewer1.ScrollChanged += (s, e) =>
                {
                    if (isScrollSyncing) return;
                    isScrollSyncing = true;
                    if (e.VerticalChange != 0)
                        scrollViewer2.ScrollToVerticalOffset(scrollViewer1.VerticalOffset);
                    if (e.HorizontalChange != 0)
                        scrollViewer2.ScrollToHorizontalOffset(scrollViewer1.HorizontalOffset);

                    isScrollSyncing = false;
                };

                scrollViewer2.ScrollChanged += (s, e) =>
                {
                    if (isScrollSyncing) return;
                    isScrollSyncing = true;
                    if (e.VerticalChange != 0)
                        scrollViewer1.ScrollToVerticalOffset(scrollViewer2.VerticalOffset);
                    if (e.HorizontalChange != 0)
                        scrollViewer1.ScrollToHorizontalOffset(scrollViewer2.HorizontalOffset);
                    isScrollSyncing = false;
                };
            }

        }

        private static ScrollViewer? GetScrollViewer(DependencyObject dep)
        {
            if (dep is ScrollViewer) return (ScrollViewer)dep;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(dep); i++)
            {
                var child = VisualTreeHelper.GetChild(dep, i);
                var result = GetScrollViewer(child);
                if (result != null) return result;
            }

            return null;
        }
        private void OnDataGridLoaded(object sender, RoutedEventArgs e)
        {
            if (!scrollSynced)
            {
                SynchronizeDataGridScroll();
                scrollSynced = true;
            }
        }
    }
}
