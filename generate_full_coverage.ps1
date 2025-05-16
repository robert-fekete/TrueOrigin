cd "TrueOrigin.IntegrationTests"
$output = $(dotnet test --collect:"xplat code coverage" --settings ../coverage.runsettings)
$file = $output.Split(" ")[-1]
$guid = $file.Split("\")[-2]
#Write-host $output
Write-host $guid

cd "../TrueOrigin.Core.Tests"
$output2 = $(dotnet test --collect:"xplat code coverage" --settings ../coverage.runsettings)
$file2 = $output2.Split(" ")[-1]
$guid2 = $file2.Split("\")[-2]
Write-host $guid2

reportgenerator -reports:"$file;$file2" -targetdir:"coveragereport" -reporttypes:Html
&"C:\Program Files\Google\Chrome\Application\chrome.exe" "$(pwd)\coveragereport\index.html"