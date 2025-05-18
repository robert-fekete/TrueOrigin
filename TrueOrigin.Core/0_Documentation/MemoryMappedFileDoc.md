# Memory mapped file

## Issues
### Using file path
You can't open the same file as a file stream and as a memory mapped file in the same process using file path.
You need to pass the file stream to the CreateFromFile method, so the memory mapped file can use the underlying
file handler. Otherwise the OS will treat it as two different processes trying to open the same file.

### Using Read access
You can't mix different access types for the same file. If you needed to open the file
in ReadWrite mode anywhere in the process (even as a stream) you need to do ReadWrite access everywhere then.

### Offset and size
#### Problem
You can only open the accessor to the point that existed when the MemoryMappedFile was created from the file stream.
If you open is explicitly you only can use the actual sizes (e.g. 502) otherwise you get the UnauthorizedAccessException. 
If you open is implicitly (CreateViewAccessor(0, 0)) you get up to the full page (e.g. N x 4096), but still not the full file.
If you try to open a bigger segment than that you get the UnauthorizedAccessException/
This also explain why the header could open the accessor without a problem, as the header always exist when we try to access it.

#### Solution
- The obvious solution would be to close and re-open the stream when a reader is created, but that would disrupt the writers.
- Another option (I chose this) is to always create the MemoryMappedFile from scratch when you need it. This will give access to 
the file content available at the time of creating the reader. There is probably some performance overhead as we re-create MemoryMappedFile's 
but that can be helped with a cache.

#### Nitty-gritty
I had a small test code that was emitting a few metrics and then tried to read them in the same process. This resulted 
in a FileStream being open and (from the stream) a memory mapped file being opened. What I experienced was that if I 
wrote more than one metric, then the reader couldn't be opened as I got an UnauthorizedException. It worked fine as 
long as I emitted a single metric. Restarting the process and reading without writing worked without any problems. This 
made it clear that it's not about the values I pass to the CreateViewAccessor, but it's about the FileStream writing somehow.
The size of the file was 70 bytes in case of a single metric and 502 in case of 10 metrics, but I got the exception even 
when I emitted only two metrics (118 bytes). Aside the file sizes an interesting observation is that in case of a single 
metric (which worked) I opened a 0 sized accessor. The reader only opens the file til the last bucket offset and in case 
of a single entry that entry is the last bucket. So I didn't open any bytes from the part that was added _after_ the file 
stream was opened.

