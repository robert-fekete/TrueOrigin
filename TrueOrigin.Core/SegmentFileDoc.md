## Layout
- The segment file starts with the header.
- The next N bytes are "sealed" records. These are already written and should be read-only.
- Then come the "active" records. These records belong to the "last bucket". This is the last timestamp in the file. 
  That bucket might not be complete yet and records may come with that timestamp. These records need to be aggregated,
  so this section of the file might change. 

## Header format (48 bytes)
- Version (1 bytes)
- IsCommitted (1 byte): 0 if it is not committed, 1 if it's fully committed
- IsSealed (1 byte): 0 if it is not sealed, 1 if it's sealed
- Reserved (1 byte): Reserved, unused
- RecordSize (4 bytes): Size of a record being written in the segment file (can depend on version)
- Last bucket start (8 bytes): Ticks of the timestamp for the last bucket start
- Last bucket offset (4 bytes): The position in the segment file of the last bucket. Counted from the beginning of the file (not the end of the header)
- Number of records in the last bucket (4 bytes): The number of buckets with the same timestamp as "Last bucket start"
- Magic bytes (6 bytes): This indicates the end of the header for validation
- Padding (18 bytes): For future use

## Record format
- Bucket start (8 bytes): Ticks of the timestamp for the bucket start
- Metric Definition ID (8 bytes): ID of the instance/type metric definition
- Min (8 bytes): Min value in the given bucket
- Max (8 bytes): Max value in the given buccket
- Sum (8 bytes): Sum of all values in the given bucket
- Count (8 bytes): The number of points aggregated in the given bucket
