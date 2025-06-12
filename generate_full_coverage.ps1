$output = $(dotnet test ./TrueOrigin.IntegrationTests/TrueOrigin.IntegrationTests.csproj --collect:"xplat code coverage" --settings ./coverage.runsettings)
$file = $output.Split(" ")[-1]
$guid = $file.Split("\")[-2]
#Write-host $output
Write-host $guid

$output2 = $(dotnet test ./TrueOrigin.Core.Tests/TrueOrigin.Core.Tests.csproj --collect:"xplat code coverage" --settings ./coverage.runsettings)
$file2 = $output2.Split(" ")[-1]
$guid2 = $file2.Split("\")[-2]
Write-host $guid2

# Disabling temporarily as this doesn't work for some reason...
# $output3 = $(dotnet test ./TrueOrigin.MetricsCollector.Tests/TrueOrigin.MetricsCollector.Tests.csproj --collect:"xplat code coverage" --settings ./coverage.runsettings)
# $file3 = $output3.Split(" ")[-1]
# $guid3 = $file3.Split("\")[-2]
# Write-host $guid3

reportgenerator -reports:"$file;$file2;$file3" -targetdir:"coveragereport" -reporttypes:Html
&"C:\Program Files\Google\Chrome\Application\chrome.exe" "$(pwd)\coveragereport\index.html"