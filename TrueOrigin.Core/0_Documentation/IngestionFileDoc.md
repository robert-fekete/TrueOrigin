## Layout
- The ingestion file starts with the header.
- The data records are length-prefixed data.

## Header format (48 bytes)
- Position (8 bytes): Describes how much of the file has been processed. Processing should re-start from this Position

## Record format
- Size (4 bytes)
- Namespace: Serialized as string: Size (4 bytes) + Data (X bytes)
- Topic: Serialized as string: Size (4 bytes) + Data (X bytes)
- Dimensions: Serialized as string: "name1:value1;name2:value2;name3:value3" => Size (4 bytes) + Data (X bytes)
- Timestamp: Serialized as a long (Ticks)
- Value: Serialized as a long
