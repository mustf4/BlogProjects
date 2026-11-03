# Recreates the article's three pull requests in a scratch Git repository and runs the gates on each one.
# Usage: ./try-scenarios.ps1 [-Performance]
#   -Performance also runs the benchmarks for base and head of the "slower" change, as the CI performance job does.
param([switch] $Performance)
$ErrorActionPreference = 'Stop'

$scratch = Join-Path ([IO.Path]::GetTempPath()) "refactor-gates-demo-$([guid]::NewGuid().ToString('N').Substring(0, 8))"
Copy-Item -Recurse (Join-Path $PSScriptRoot 'sample-repo') "$scratch/repo"
# Build output from an earlier build of sample-repo would make MSBuild skip compiling the changed code.
Get-ChildItem "$scratch/repo" -Recurse -Directory -Include bin, obj | Remove-Item -Recurse -Force
Push-Location "$scratch/repo"
try {
    git init --quiet --initial-branch main
    git add --all
    git commit --quiet -m 'Base'

    $scenarios = @(
        @{ Name = 'format-only'; Mechanical = $true;  Expected = 'passes: the compiled assembly is identical' }
        @{ Name = 'api-change';  Mechanical = $false; Expected = 'fails: the public API changed' }
        @{ Name = 'slower';      Mechanical = $false; Expected = 'passes: same API, so only the performance gate can catch it' }
    )
    foreach ($scenario in $scenarios) {
        git checkout --quiet -b $scenario.Name main
        Copy-Item (Join-Path $PSScriptRoot "scenarios/$($scenario.Name)/Pricing.cs") src/Contoso.Pricing/Pricing.cs
        # Copy-Item keeps the file's old timestamp, which would make the incremental build reuse the previous output.
        (Get-Item src/Contoso.Pricing/Pricing.cs).LastWriteTime = Get-Date
        git commit --quiet -am $scenario.Name

        Write-Host "`n=== $($scenario.Name): expected to say it $($scenario.Expected)"
        ./scripts/refactor-gates.ps1 -BaseRef main -Projects src/Contoso.Pricing/Contoso.Pricing.csproj `
            -RequireIdenticalAssemblies:$scenario.Mechanical
        Write-Host "=== exit code $LASTEXITCODE"
    }

    if ($Performance) {
        Write-Host "`n=== slower: performance gate, base and head benchmarked on this machine"
        git checkout --quiet slower
        git worktree add --quiet --detach "$scratch/base" main
        # BenchmarkDotNet rebuilds the benchmark project it finds under the current directory, not the one passed
        # to dotnet run, so each side must run from its own folder.
        Push-Location "$scratch/base"
        dotnet run -c Release --project bench/Contoso.Benchmarks -- --filter '*' --exporters json --artifacts "$scratch/perf/base" | Out-Null
        Pop-Location
        dotnet run -c Release --project bench/Contoso.Benchmarks -- --filter '*' --exporters json --artifacts "$scratch/perf/head" | Out-Null
        dotnet run -c Release --project tools/BenchCompare -- "$scratch/perf/base" "$scratch/perf/head" 10
        Write-Host "=== exit code $LASTEXITCODE"
    }
}
finally {
    Pop-Location
    Remove-Item -Recurse -Force $scratch -ErrorAction SilentlyContinue
}
