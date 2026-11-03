# Compares the pull request (head) with its base: public API, and optionally byte-for-byte output.
# Usage: ./scripts/refactor-gates.ps1 -BaseRef origin/main -Projects src/Contoso.Pricing/Contoso.Pricing.csproj [-RequireIdenticalAssemblies]
param(
    [Parameter(Mandatory)] [string] $BaseRef,
    [Parameter(Mandatory)] [string[]] $Projects,
    [switch] $RequireIdenticalAssemblies
)
$ErrorActionPreference = 'Stop'
$work = Join-Path ([IO.Path]::GetTempPath()) "refactor-gates-$([guid]::NewGuid().ToString('N'))"
git worktree add --detach "$work/base" $BaseRef | Out-Null
try {
    dotnet tool restore | Out-Null
    $failures = @()
    foreach ($project in $Projects) {
        $name = [IO.Path]::GetFileNameWithoutExtension($project)
        foreach ($side in 'base', 'head') {
            $root = if ($side -eq 'base') { "$work/base" } else { '.' }
            # Deterministic output with source paths mapped, so the same source builds the same bytes in any folder.
            # No PDB: line numbers would differ after reformatting even when the IL does not.
            # No commit hash: the SDK adds it to the informational version, and base and head are different commits.
            dotnet build "$root/$project" -c Release -p:ContinuousIntegrationBuild=true -p:Deterministic=true `
                -p:DebugType=none -p:IncludeSourceRevisionInInformationalVersion=false `
                -o "$work/out/$side/$name" | Out-Null
            if ($LASTEXITCODE) { throw "The $side build of $project failed." }
        }

        $left = "$work/out/base/$name/$name.dll"
        $right = "$work/out/head/$name/$name.dll"
        dotnet apicompat --left-assembly $left --right-assembly $right
        if ($LASTEXITCODE) { $failures += "${name}: the public API changed." }

        if ($RequireIdenticalAssemblies -and (Get-FileHash $left).Hash -ne (Get-FileHash $right).Hash) {
            $failures += "${name}: the change was declared mechanical, but the compiled assembly differs."
        }
    }
    if ($failures) {
        $failures | ForEach-Object { Write-Host "FAILED: $_" }
        exit 1
    }
    Write-Host 'All refactoring gates passed.'
}
finally {
    git worktree remove --force "$work/base"
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}
