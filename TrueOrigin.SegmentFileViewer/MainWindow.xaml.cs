using Microsoft.Win32;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace CsvViewer
{
    public partial class MainWindow : Window
    {
        private readonly int SEGMENT_FILE_RECORD_SIZE = 48;
        private readonly int SEGMENT_FILE_HEADER_SIZE = 22;
        private readonly int SEGMENT_FILE_RECORDS_START = 22;
        private string filePath = @"D:\TrueOrigin\Store\bucket_1m\TestNS\Metrics_Client\20250506.bin";

        public MainWindow()
        {
            InitializeComponent();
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

        private (DataTable, DataTable, DataTable, DataTable) LoadSegmentFile(string path)
        {
            var headerTable = new DataTable();
            var headerByteTable = new DataTable();
            headerTable.Columns.Add("Version");
            headerTable.Columns.Add("Is Committed");
            headerTable.Columns.Add("RecordSize");
            headerTable.Columns.Add("Last Bucket Start");
            headerTable.Columns.Add("Last Bucket Offset");
            headerTable.Columns.Add("Records in last bucket");
            headerByteTable.Columns.Add("Version", typeof(string));
            headerByteTable.Columns.Add("Is Committed", typeof(string));
            headerByteTable.Columns.Add("RecordSize", typeof(string));
            headerByteTable.Columns.Add("Last Bucket Start", typeof(string));
            headerByteTable.Columns.Add("Last Bucket Offset", typeof(string));
            headerByteTable.Columns.Add("Records in last bucket", typeof(string));

            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read)) 
            {
                {

                    var buffer = new byte[SEGMENT_FILE_HEADER_SIZE];
                    var readCount = fileStream.Read(buffer, 0, buffer.Length);
                    var headerValues = new List<object>();
                    var headerByteValues = new List<string>();
                    var offset = 0;
                    offset = ReadByte(buffer, offset, readCount, headerValues, headerByteValues); // Version
                    offset = ReadByte(buffer, offset, readCount, headerValues, headerByteValues); // IsCommitted
                    offset = ReadInt(buffer, offset, readCount, headerValues, headerByteValues); // Record Size
                    offset = ReadDateTime(buffer, offset, readCount, headerValues, headerByteValues); // Last bucket start
                    offset = ReadInt(buffer, offset, readCount, headerValues, headerByteValues); // Last bucket offset
                    offset = ReadInt(buffer, offset, readCount, headerValues, headerByteValues); // Number of records in last bucket

                    headerTable.Rows.Add(headerValues.ToArray());
                    headerByteTable.Rows.Add(headerByteValues.ToArray());
                }

                int rowCount = 0;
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

                fileStream.Seek(SEGMENT_FILE_RECORDS_START, SeekOrigin.Begin);
                var dataValues = new List<object>();
                var dataByteValues = new List<string>();
                var dataBuffer = new byte[SEGMENT_FILE_RECORD_SIZE];
                while (fileStream.Position < fileStream.Length && rowCount < 100)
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

                return (headerTable, headerByteTable, dataTable, dataByteTable);
            }

        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            ReadSegmentFile();
        }

        private void ReadSegmentFile()
        {
            (var headerTable, var headerByteTable, var dataTable, var dataByteTable) = LoadSegmentFile(filePath);
            HeaderGrid.ItemsSource = headerTable.DefaultView;
            HeaderByteGrid.ItemsSource = headerByteTable.DefaultView;
            DataGrid.ItemsSource = dataTable.DefaultView;
            DataByteGrid.ItemsSource = dataByteTable.DefaultView;
        }

        private int ReadByte(byte[] buffer, int offset, int readCount, List<object> values, List<string> byteValues)
        {
            if (offset + 1> readCount)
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
    }
}
