$output = $(dotnet test .\TrueOrigin.Core.Tests\TrueOrigin.Core.Tests.csproj --collect:"xplat code coverage" --settings ./coverage.runsettings)
$file = $output.Split(" ")[-1]
$guid = $file.Split("\")[-2]
Write-host $guid


# Disabling temporarily as this doesn't work for some reason...
# $output3 = $(dotnet test .\TrueOrigin.MetricsCollector.Tests\TrueOrigin.MetricsCollector.Tests.csproj --no-build --collect:"xplat code coverage" --settings ./coverage.runsettings)
# Write-host $output3
# $file3 = $output3.Split(" ")[-1]
# $guid3 = $file3.Split("\")[-2]
# Write-host $guid3


reportgenerator -reports:"$file;$file3" -targetdir:"coveragereport" -reporttypes:Html
&"C:\Program Files\Google\Chrome\Application\chrome.exe" "$(pwd)\coveragereport\index.html"