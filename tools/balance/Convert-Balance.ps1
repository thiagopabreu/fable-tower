<#
.SYNOPSIS
Converts the balance Resources to one file per creature (embedded ability) and one file per synergy.

.DESCRIPTION
Deterministic and Godot-free. Values are copied as text from the current .tres files and from the constants of
CombatSynergies.cs / CombatSimulation.cs; no float or Color is parsed again. The canonical snapshot lists
"species.field=value" and "synergy.field=value" (old names mapped to the new ones, absent properties filled with the
property default) before and after the conversion, and the two must be identical.

Steps: Before (snapshot of the old layout), Convert (writes the new files), After (snapshot of the new layout),
Compare (exit code 1 when the snapshots differ), All (the four in order).
The legacy constants are read from ConstantsRoot (default Root) and must still exist there when Convert runs.

ONE-TIME MIGRATION TOOL. It was used once, to move the balance data to one file per creature and per synergy.
The Before and Convert steps depend on constants that no longer exist in the current code (the synergy constants of
CombatSynergies.cs and ProjectileImpactRange of CombatSimulation.cs) and on the old roster layout, so they only work
with -ConstantsRoot pointing to a checkout from before the refactoring (for example commit a6c9803). After and
Compare only read the new layout.

.EXAMPLE
git worktree add --detach $env:TEMP\fable-old a6c9803
.\tools\balance\Convert-Balance.ps1 -ConstantsRoot $env:TEMP\fable-old -SnapshotDir $env:TEMP\snap -Label run
#>
[CmdletBinding()]
param(
    [string] $Root,
    [string] $ConstantsRoot,
    [Parameter(Mandatory)] [string] $SnapshotDir,
    [string] $Label = 'run',
    [ValidateSet('All', 'Before', 'Convert', 'After', 'Compare')] [string] $Step = 'All'
)

$ErrorActionPreference = 'Stop'
if (-not $Root) { $Root = (Resolve-Path (Join-Path (Split-Path -Parent $PSCommandPath) '..\..')).Path }
if (-not $ConstantsRoot) { $ConstantsRoot = $Root }
$utf8 = New-Object System.Text.UTF8Encoding($false)
$alliedRoster = 'balance/AlliedCreatures.tres'
$enemyRoster = 'balance/EnemyCreatures.tres'
$rulesFile = 'balance/GameRules.tres'
$synergyFiles = [ordered]@{ human = 'balance/synergies/race/human.tres'; warrior = 'balance/synergies/class/warrior.tres'; mage = 'balance/synergies/class/mage.tres' }
$categoryNames = @('Race', 'Class')
$effectNames = @('MaxHealthFlat', 'AttackMultiplier', 'PowerMultiplier')

# Old TimedAttackDefinition property -> new location (C = creature, A = ability).
$timedMap = @{
    BasicContact = 'C:BasicContact'; BasicDuration = 'C:BasicDuration'
    SpecialName = 'A:Name'; BasicHitsPerSpecial = 'A:BasicHitsRequired'; SpecialScaling = 'A:Scaling'
    SpecialDamage = 'A:FixedDamage'; SpecialRatio = 'A:Ratio'; SpecialContact = 'A:Contact'
    SpecialDuration = 'A:Duration'; SpecialProjectileFlight = 'A:ProjectileFlight'
}
$abilityOrder = @('Name', 'Scaling', 'FixedDamage', 'Ratio', 'Contact', 'Duration', 'ProjectileFlight', 'ProjectileRange', 'MaxMana', 'ManaPerHit', 'BasicHitsRequired')
$creatureFields = [ordered]@{
    SpeciesId = '""'; resource_name = '""'; DisplayName = '""'; Race = '""'; ClassName = '""'; Level = '0'
    BaseHealth = '0'; BaseDamage = '0'; BasePower = '0'; AttackInterval = '0'; AttackRange = '0'; ManaCost = '0'
    CardTint = 'Color(0, 0, 0, 1)'; BasicContact = '0'; BasicDuration = '0'; AtlasColumn = '-1'; SpriteSize = '80'
    FirstEncounterFloor = '1'; BellStrikeInterval = '0'; BellStrikeDamage = '0'
}
$abilityDefaults = @{ Name = '""'; Scaling = '0'; FixedDamage = '0'; Ratio = '0'; Contact = '0'; Duration = '0'
    ProjectileFlight = '0'; ProjectileRange = '0'; MaxMana = '0'; ManaPerHit = '0'; BasicHitsRequired = '0' }

function Resolve-RepoPath([string] $Base, [string] $Relative) { Join-Path $Base ($Relative -replace '/', [IO.Path]::DirectorySeparatorChar) }

function Read-Tres([string] $Path) {
    $tres = @{ Header = ''; Ext = [ordered]@{}; Subs = [ordered]@{}; Resource = [ordered]@{} }
    $current = $null
    foreach ($line in [IO.File]::ReadAllLines($Path)) {
        if ($line -match '^\[gd_resource') { $tres.Header = $line; continue }
        if ($line -match '^\[(\w+)(.*)\]\s*$') {
            $kind = $Matches[1]
            $attrs = @{}
            foreach ($m in [regex]::Matches($Matches[2], '(\w+)="([^"]*)"')) { $attrs[$m.Groups[1].Value] = $m.Groups[2].Value }
            if ($kind -eq 'ext_resource') { $tres.Ext[$attrs.id] = @{ Type = $attrs.type; Path = $attrs.path; Line = $line }; $current = $null }
            elseif ($kind -eq 'sub_resource') { $tres.Subs[$attrs.id] = [ordered]@{}; $current = $tres.Subs[$attrs.id] }
            elseif ($kind -eq 'resource') { $current = $tres.Resource }
            continue
        }
        if ($null -ne $current -and $line -match '^([\w]+) = (.*)$') { $current[$Matches[1]] = $Matches[2] }
    }
    $tres
}

function Get-RefId([string] $Value, [string] $Kind) {
    if ($Value -match ('^' + $Kind + 'Resource\("([^"]+)"\)$')) { return $Matches[1] }
    throw "Expected $Kind reference, got: $Value"
}

function Get-Slug([string] $SpeciesId) { $SpeciesId -replace '_', '-' }

function Get-Constant([string] $Text, [string] $Name) {
    $m = [regex]::Match($Text, 'const\s+\w+\s+' + [regex]::Escape($Name) + '\s*=\s*([^;]+);')
    if (-not $m.Success) { throw "Constant $Name not found." }
    $m.Groups[1].Value.Trim()
}

# Numeric constants are doubles in the Resource: an integer literal gets ".0", as Godot writes it.
function ConvertTo-DoubleText([string] $Literal) { if ($Literal -match '^-?\d+$') { "$Literal.0" } else { $Literal } }

function Get-LegacySynergies {
    $text = [IO.File]::ReadAllText((Resolve-RepoPath $ConstantsRoot 'combat/CombatSynergies.cs'))
    $threshold = Get-Constant $text 'Threshold'
    $specs = @(
        @{ Id = 'human'; Category = 0; TraitConst = 'Human'; Effect = 0; ValueConst = 'HumanMaxHealthBonus' },
        @{ Id = 'warrior'; Category = 1; TraitConst = 'Warrior'; Effect = 1; ValueConst = 'WarriorAttackMultiplier' },
        @{ Id = 'mage'; Category = 1; TraitConst = 'Mage'; Effect = 2; ValueConst = 'MagePowerMultiplier' })
    foreach ($spec in $specs) {
        [pscustomobject]@{
            Id = $spec.Id; Category = $spec.Category; Trait = (Get-Constant $text $spec.TraitConst).Trim('"')
            Threshold = $threshold; Effect = $spec.Effect; Value = (ConvertTo-DoubleText (Get-Constant $text $spec.ValueConst))
        }
    }
}

function Get-LegacyProjectileRange {
    $text = [IO.File]::ReadAllText((Resolve-RepoPath $ConstantsRoot 'combat/CombatSimulation.cs'))
    ConvertTo-DoubleText (Get-Constant $text 'ProjectileImpactRange')
}

# ---------- Snapshot ----------

function Add-CreatureLines($Lines, [string] $Species, $Creature, $Ability, $ExtPaths, [string] $VisualsRef) {
    foreach ($field in $creatureFields.Keys) {
        $value = if ($Creature.Contains($field)) { $Creature[$field] } else { $creatureFields[$field] }
        $Lines.Add("$Species.$field=$value")
    }
    $visuals = if ($VisualsRef) { $ExtPaths[$VisualsRef] } else { '' }
    $Lines.Add("$Species.Visuals=$visuals")
    if ($null -eq $Ability) { $Lines.Add("$Species.Ability=none"); return }
    $Lines.Add("$Species.Ability=present")
    foreach ($field in $abilityOrder) {
        $value = if ($Ability.Contains($field)) { $Ability[$field] } else { $abilityDefaults[$field] }
        $Lines.Add("$Species.Ability.$field=$value")
    }
}

function Get-OldSnapshotLines {
    $lines = New-Object System.Collections.Generic.List[string]
    $legacyRange = Get-LegacyProjectileRange
    foreach ($rosterPath in @($alliedRoster, $enemyRoster)) {
        $tres = Read-Tres (Resolve-RepoPath $Root $rosterPath)
        $extPaths = @{}; foreach ($id in $tres.Ext.Keys) { $extPaths[$id] = $tres.Ext[$id].Path }
        $ids = [regex]::Matches($tres.Resource['Species'], 'SubResource\("([^"]+)"\)') | ForEach-Object { $_.Groups[1].Value }
        $lines.Add("$rosterPath.count=$(@($ids).Count)")
        foreach ($extra in @('HealthPerFloor', 'DamagePerFloor', 'FinalBossId')) {
            if ($tres.Resource.Contains($extra)) { $lines.Add("$rosterPath.$extra=$($tres.Resource[$extra])") }
        }
        foreach ($id in $ids) {
            $old = $tres.Subs[$id]
            $creature = [ordered]@{}; $ability = $null
            foreach ($key in $old.Keys) {
                if ($key -in @('script', 'Visuals', 'TimedAttack', 'MaxMana', 'ManaPerHit')) { continue }
                $creature[$key] = $old[$key]
            }
            if ($old.Contains('TimedAttack')) {
                $ability = [ordered]@{}
                $timed = $tres.Subs[(Get-RefId $old['TimedAttack'] 'Sub')]
                foreach ($key in $timed.Keys) {
                    if ($key -eq 'script') { continue }
                    $target = $timedMap[$key].Split(':')
                    if ($target[0] -eq 'C') { $creature[$target[1]] = $timed[$key] } else { $ability[$target[1]] = $timed[$key] }
                }
                foreach ($key in @('MaxMana', 'ManaPerHit')) { if ($old.Contains($key)) { $ability[$key] = $old[$key] } }
                if ($timed.Contains('SpecialProjectileFlight')) { $ability['ProjectileRange'] = $legacyRange }
            }
            elseif ($old.Contains('MaxMana') -or $old.Contains('ManaPerHit')) { throw "Mana without ability in $id." }
            $visualsRef = if ($old.Contains('Visuals')) { Get-RefId $old['Visuals'] 'Ext' } else { $null }
            Add-CreatureLines $lines $creature['SpeciesId'].Trim('"') $creature $ability $extPaths $visualsRef
        }
    }
    foreach ($s in Get-LegacySynergies) {
        $prefix = $s.Id
        $lines.Add("$prefix.Id=$($s.Id)"); $lines.Add("$prefix.Category=$($categoryNames[$s.Category])")
        $lines.Add("$prefix.Trait=$($s.Trait)"); $lines.Add("$prefix.Threshold=$($s.Threshold)")
        $lines.Add("$prefix.Effect=$($effectNames[$s.Effect])"); $lines.Add("$prefix.Value=$($s.Value)")
    }
    $lines
}

function Get-NewSnapshotLines {
    $lines = New-Object System.Collections.Generic.List[string]
    foreach ($rosterPath in @($alliedRoster, $enemyRoster)) {
        $roster = Read-Tres (Resolve-RepoPath $Root $rosterPath)
        $items = [regex]::Match($roster.Resource['Species'], '\]\(\[(.*)\]\)$').Groups[1].Value
        $ids = @([regex]::Matches($items, 'ExtResource\("([^"]+)"\)') | ForEach-Object { $_.Groups[1].Value })
        $lines.Add("$rosterPath.count=$($ids.Count)")
        foreach ($extra in @('HealthPerFloor', 'DamagePerFloor', 'FinalBossId')) {
            if ($roster.Resource.Contains($extra)) { $lines.Add("$rosterPath.$extra=$($roster.Resource[$extra])") }
        }
        foreach ($id in $ids) {
            $file = $roster.Ext[$id].Path -replace '^res://', ''
            $tres = Read-Tres (Resolve-RepoPath $Root $file)
            $extPaths = @{}; foreach ($ext in $tres.Ext.Keys) { $extPaths[$ext] = $tres.Ext[$ext].Path }
            $creature = [ordered]@{}
            foreach ($key in $tres.Resource.Keys) { if ($key -notin @('script', 'Visuals', 'Ability')) { $creature[$key] = $tres.Resource[$key] } }
            $ability = $null
            if ($tres.Resource.Contains('Ability')) {
                $ability = [ordered]@{}
                $sub = $tres.Subs[(Get-RefId $tres.Resource['Ability'] 'Sub')]
                foreach ($key in $sub.Keys) { if ($key -ne 'script') { $ability[$key] = $sub[$key] } }
            }
            $visualsRef = if ($tres.Resource.Contains('Visuals')) { Get-RefId $tres.Resource['Visuals'] 'Ext' } else { $null }
            Add-CreatureLines $lines $creature['SpeciesId'].Trim('"') $creature $ability $extPaths $visualsRef
        }
    }
    $rules = Read-Tres (Resolve-RepoPath $Root $rulesFile)
    $listedItems = [regex]::Match($rules.Resource['Synergies'], '\]\(\[(.*)\]\)$').Groups[1].Value
    $listed = @([regex]::Matches($listedItems, 'ExtResource\("([^"]+)"\)') | ForEach-Object { $rules.Ext[$_.Groups[1].Value].Path })
    $expected = @($synergyFiles.Values | ForEach-Object { "res://$_" })
    if (($listed -join '|') -cne ($expected -join '|')) { throw "GameRules.Synergies lists: $($listed -join ', ')" }
    foreach ($id in $synergyFiles.Keys) {
        $res = (Read-Tres (Resolve-RepoPath $Root $synergyFiles[$id])).Resource
        $lines.Add("$id.Id=$($res['Id'].Trim('"'))"); $lines.Add("$id.Category=$($categoryNames[[int]$res['Category']])")
        $lines.Add("$id.Trait=$($res['Trait'].Trim('"'))"); $lines.Add("$id.Threshold=$($res['Threshold'])")
        $lines.Add("$id.Effect=$($effectNames[[int]$res['Effect']])"); $lines.Add("$id.Value=$($res['Value'])")
    }
    $lines
}

# Both snapshots keep the .tres syntax for creature strings; synergy strings are written unquoted in both.
function Write-Snapshot([string] $Name, $Lines) {
    New-Item -ItemType Directory -Force -Path $SnapshotDir | Out-Null
    $path = Join-Path $SnapshotDir "$Label-$Name.txt"
    [IO.File]::WriteAllText($path, (($Lines -join "`n") + "`n"), $utf8)
    Write-Host "Snapshot '$Name': $($Lines.Count) lines -> $path"
}

# ---------- Conversion ----------

function Write-Text([string] $RelativePath, [string[]] $Lines) {
    $path = Resolve-RepoPath $Root $RelativePath
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $path) | Out-Null
    [IO.File]::WriteAllText($path, (($Lines -join "`n") + "`n"), $utf8)
}

function Convert-Roster([string] $RosterPath, [string] $Directory) {
    $tres = Read-Tres (Resolve-RepoPath $Root $RosterPath)
    if ($tres.Subs.Count -eq 0) { throw "$RosterPath is not in the old layout." }
    $legacyRange = Get-LegacyProjectileRange
    $scripts = @($tres.Ext.Values | Where-Object { $_.Type -eq 'Script' -and $_.Path -notmatch 'TimedAttackDefinition' })
    $abilityScript = '[ext_resource type="Script" path="res://balance/AbilityDefinition.cs" id="{0}_ability"]'
    $definitionLine = ($scripts | Where-Object { $_.Path -match 'CreatureDefinition\.cs$' }).Line
    $ids = [regex]::Matches($tres.Resource['Species'], 'SubResource\("([^"]+)"\)') | ForEach-Object { $_.Groups[1].Value }
    $rosterExt = New-Object System.Collections.Generic.List[string]
    $rosterRefs = New-Object System.Collections.Generic.List[string]
    $index = 3
    foreach ($id in $ids) {
        $old = $tres.Subs[$id]
        $speciesId = $old['SpeciesId'].Trim('"')
        $relative = "$Directory/$(Get-Slug $speciesId).tres"
        $ext = New-Object System.Collections.Generic.List[string]
        $ext.Add('[ext_resource type="Script" path="res://balance/CreatureDefinition.cs" id="1_definition"]')
        $visualsId = $null
        if ($old.Contains('Visuals')) {
            $visualsId = '2_visuals'
            $ext.Add(('[ext_resource type="Resource" path="{0}" id="{1}"]' -f $tres.Ext[(Get-RefId $old['Visuals'] 'Ext')].Path, $visualsId))
        }
        $abilityId = "$($ext.Count + 1)_ability"
        $body = New-Object System.Collections.Generic.List[string]
        $sub = New-Object System.Collections.Generic.List[string]
        $hasTimed = $old.Contains('TimedAttack')
        if ($hasTimed) {
            $ext.Add(($abilityScript -f ($ext.Count + 1)))
            $timed = $tres.Subs[(Get-RefId $old['TimedAttack'] 'Sub')]
            $ability = @{}
            foreach ($key in $timed.Keys) {
                if ($key -eq 'script') { continue }
                $target = $timedMap[$key].Split(':')
                if ($target[0] -eq 'A') { $ability[$target[1]] = $timed[$key] }
            }
            foreach ($key in @('MaxMana', 'ManaPerHit')) { if ($old.Contains($key)) { $ability[$key] = $old[$key] } }
            if ($timed.Contains('SpecialProjectileFlight')) { $ability['ProjectileRange'] = $legacyRange }
            $sub.Add("[sub_resource type=`"Resource`" id=`"Ability_$speciesId`"]")
            $sub.Add("script = ExtResource(`"$abilityId`")")
            foreach ($field in $abilityOrder) { if ($ability.ContainsKey($field)) { $sub.Add("$field = $($ability[$field])") } }
            $sub.Add('')
        }
        if ($old.Contains('resource_name')) { $body.Add("resource_name = $($old['resource_name'])") }
        $body.Add('script = ExtResource("1_definition")')
        foreach ($key in $old.Keys) {
            if ($key -in @('resource_name', 'script', 'MaxMana', 'ManaPerHit')) { continue }
            if ($key -eq 'Visuals') { $body.Add("Visuals = ExtResource(`"$visualsId`")") }
            elseif ($key -eq 'TimedAttack') {
                foreach ($basic in @('BasicContact', 'BasicDuration')) { if ($timed.Contains($basic)) { $body.Add("$basic = $($timed[$basic])") } }
                $body.Add("Ability = SubResource(`"Ability_$speciesId`")")
            }
            else { $body.Add("$key = $($old[$key])") }
        }
        $out = @('[gd_resource type="Resource" script_class="CreatureDefinition" format=3]', '') + $ext + @('') + $sub + @('[resource]') + $body
        Write-Text $relative $out
        $refId = "${index}_$speciesId"; $index++
        $rosterExt.Add(('[ext_resource type="Resource" path="res://{0}" id="{1}"]' -f $relative, $refId))
        $rosterRefs.Add("ExtResource(`"$refId`")")
    }
    $rosterScript = ($scripts | Where-Object { $_.Path -match 'Roster\.cs$' }).Line
    $definitionId = [regex]::Match($definitionLine, 'id="([^"]+)"').Groups[1].Value
    $rosterId = [regex]::Match($rosterScript, 'id="([^"]+)"').Groups[1].Value
    $res = @($tres.Header, '', $rosterScript, $definitionLine) + $rosterExt + @('', '[resource]', "script = ExtResource(`"$rosterId`")",
        "Species = Array[ExtResource(`"$definitionId`")]([$($rosterRefs -join ', ')])")
    foreach ($key in $tres.Resource.Keys) { if ($key -notin @('script', 'Species')) { $res += "$key = $($tres.Resource[$key])" } }
    Write-Text $RosterPath $res
}

function Convert-Synergies {
    foreach ($s in Get-LegacySynergies) {
        $dir = if ($s.Category -eq 0) { 'race' } else { 'class' }
        Write-Text "balance/synergies/$dir/$($s.Id).tres" @(
            '[gd_resource type="Resource" script_class="SynergyDefinition" format=3]', '',
            '[ext_resource type="Script" path="res://balance/SynergyDefinition.cs" id="1_synergy"]', '',
            '[resource]', 'script = ExtResource("1_synergy")', "Id = `"$($s.Id)`"", "Category = $($s.Category)",
            "Trait = `"$($s.Trait)`"", "Threshold = $($s.Threshold)", "Effect = $($s.Effect)", "Value = $($s.Value)")
    }
    # GameRules.tres only gains the ext_resource lines and the Synergies line; every other line stays byte for byte.
    $path = Resolve-RepoPath $Root $rulesFile
    $text = [IO.File]::ReadAllText($path)
    if ($text -match '(?m)^Synergies = ') { throw "$rulesFile already lists the synergies." }
    $lines = [System.Collections.Generic.List[string]]($text -split "`n")
    $lastExt = -1
    for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i] -match '^\[ext_resource ') { $lastExt = $i } }
    if ($lastExt -lt 0) { throw "$rulesFile has no ext_resource." }
    $added = @('[ext_resource type="Script" path="res://balance/SynergyDefinition.cs" id="2_synergy"]')
    $refs = @()
    $n = 3
    foreach ($id in $synergyFiles.Keys) {
        $added += "[ext_resource type=`"Resource`" path=`"res://$($synergyFiles[$id])`" id=`"${n}_$id`"]"
        $refs += "ExtResource(`"${n}_$id`")"; $n++
    }
    $lines.InsertRange($lastExt + 1, [string[]] $added)
    while ($lines.Count -gt 0 -and $lines[$lines.Count - 1] -eq '') { $lines.RemoveAt($lines.Count - 1) }
    $lines.Add("Synergies = Array[ExtResource(`"2_synergy`")]([$($refs -join ', ')])")
    [IO.File]::WriteAllText($path, (($lines -join "`n") + "`n"), $utf8)
}

function Invoke-Compare {
    $before = [IO.File]::ReadAllText((Join-Path $SnapshotDir "$Label-before.txt"))
    $after = [IO.File]::ReadAllText((Join-Path $SnapshotDir "$Label-after.txt"))
    if ($before -ceq $after) { Write-Host "Snapshot diff ($Label): EMPTY ($(($before -split "`n").Count - 1) lines compared)"; return }
    $a = $before -split "`n"; $b = $after -split "`n"
    Compare-Object $a $b -CaseSensitive | ForEach-Object { Write-Host "$($_.SideIndicator) $($_.InputObject)" }
    Write-Host "Snapshot diff ($Label): NOT EMPTY"
    exit 1
}

if ($Step -in 'All', 'Before') { Write-Snapshot 'before' (Get-OldSnapshotLines) }
if ($Step -in 'All', 'Convert') {
    Convert-Roster $alliedRoster 'balance/creatures'
    Convert-Roster $enemyRoster 'balance/creatures/enemies'
    Convert-Synergies
    Write-Host 'Converted rosters, creatures and synergies.'
}
if ($Step -in 'All', 'After') { Write-Snapshot 'after' (Get-NewSnapshotLines) }
if ($Step -in 'All', 'Compare') { Invoke-Compare }
