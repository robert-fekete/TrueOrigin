cd "TrueOrigin.IntegrationTests"
$output = $(dotnet test --collect:"xplat code coverage")
$file = $output.Split(" ")[-1]
$guid = $file.Split("\")[-2]
Write-host $guid

reportgenerator -reports:"$file" -targetdir:"coveragereport" -reporttypes:Html
&"C:\Program Files\Google\Chrome\Application\chrome.exe" "$(pwd)\coveragereport\index.html"