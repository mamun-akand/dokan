<#
    Loads a tab-separated export of another shop's item list into dbo.ItemReference, replacing
    whatever that source had before, then fills BarcodeKey (the one standard barcode form).

    Expected columns, in this order (a header line and SSMS's "(N rows affected)" footer are skipped):
      ItemId, ItemName, ItemCode, Barcode, PrintedItemCode, ItemCategoryName, ItemSubCategoryName,
      MinorCategoryName, UomName, CurrentSellingPrice, IsActive, LastActionTime [, AccountId [, anything - ignored]]

    With the 13th AccountId column each shop becomes its own source ("<Source>-<AccountId>"), so a
    reload replaces only the shops in the file. Repeats of the same barcode + name in one shop load once.

    Local:  .\Load-ItemReference.ps1 -Path H:\Projects\shwapno\shwapno_items.tsv
            .\Load-ItemReference.ps1 -Path H:\Projects\shwapno\other_shops.tsv -Source ipos
    Azure:  .\Load-ItemReference.ps1 -Path ... -ConnectionString $env:DOKAN_SQL
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Path,
    [string] $Source   = 'shwapno',
    [string] $Server   = '(localdb)\MSSQLLocalDB',
    [string] $Database = 'ECommerceSaaS',
    [string] $ConnectionString
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not (Test-Path $Path)) { throw "File not found: $Path" }
if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    $ConnectionString = "Server=$Server;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True"
}

function Text([string] $value, [int] $max) {
    $v = $value.Trim()
    if ($v -eq '' -or $v -eq 'NULL') { return [DBNull]::Value }
    if ($v.Length -gt $max) { $v = $v.Substring(0, $max) }
    return $v
}

$table = New-Object System.Data.DataTable
foreach ($c in 'Source', 'SourceItemId', 'ItemName', 'ItemCode', 'Barcode', 'PrintedItemCode', 'CategoryName',
               'SubCategoryName', 'MinorCategoryName', 'UomName', 'Mrp', 'IsActive', 'SourceUpdatedAt') {
    [void] $table.Columns.Add($c)
}
$table.Columns['SourceItemId'].DataType = [int]
$table.Columns['Mrp'].DataType = [decimal]
$table.Columns['IsActive'].DataType = [bool]
$table.Columns['SourceUpdatedAt'].DataType = [datetime]

$culture = [Globalization.CultureInfo]::InvariantCulture
$skipped = 0
$repeats = 0
$sources = New-Object 'System.Collections.Generic.HashSet[string]'
$seen = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)

foreach ($line in [IO.File]::ReadLines($Path, [Text.Encoding]::UTF8)) {
    if ([string]::IsNullOrWhiteSpace($line)) { continue }
    if ($line -match '^\(\d+ rows? affected\)') { break }

    $p = $line.Split("`t")
    $id = 0
    if ($p.Length -lt 12 -or $p.Length -gt 14 -or -not [int]::TryParse($p[0].Trim(), [ref] $id)) { $skipped++; continue }

    $name = Text $p[1] 300
    if ($name -is [DBNull]) { $skipped++; continue }

    $rowSource = $Source
    if ($p.Length -ge 13) { $rowSource = '{0}-{1}' -f $Source, $p[12].Trim() }
    if (-not $seen.Add(('{0}|{1}|{2}' -f $rowSource, $p[3].Trim(), $name))) { $repeats++; continue }
    [void] $sources.Add($rowSource)

    $row = $table.NewRow()
    $row.Source            = $rowSource
    $row.SourceItemId      = $id
    $row.ItemName          = $name
    $row.ItemCode          = Text $p[2] 100
    $row.Barcode           = Text $p[3] 100
    $row.PrintedItemCode   = Text $p[4] 100
    $row.CategoryName      = Text $p[5] 150
    $row.SubCategoryName   = Text $p[6] 150
    $row.MinorCategoryName = Text $p[7] 150
    $row.UomName           = Text $p[8] 50

    $mrp = [decimal] 0
    if ([decimal]::TryParse($p[9].Trim(), [Globalization.NumberStyles]::Number, $culture, [ref] $mrp)) { $row.Mrp = [Math]::Round($mrp, 2) } else { $row.Mrp = [DBNull]::Value }
    $row.IsActive = ($p[10].Trim() -ne '0')

    $when = [datetime]::MinValue
    if ([datetime]::TryParse($p[11].Trim(), $culture, [Globalization.DateTimeStyles]::None, [ref] $when)) { $row.SourceUpdatedAt = $when } else { $row.SourceUpdatedAt = [DBNull]::Value }

    $table.Rows.Add($row)
}

Write-Host ("Read {0} rows from {1} ({2} lines skipped, {3} repeats dropped)." -f $table.Rows.Count, (Split-Path -Leaf $Path), $skipped, $repeats)

# The same rules as BarcodeKey.Normalise in the scan engine: trim, drop a leading "ex", digits only,
# then 8 stays 8, 11 -> '00'+, 12 -> '0'+, 13 stays, 14 starting with 0 -> its last 13; anything else is no barcode.
$fillKeys = @"
UPDATE r
SET BarcodeKey = k.KeyValue
FROM dbo.ItemReference r
CROSS APPLY (SELECT CASE WHEN LTRIM(RTRIM(r.Barcode)) LIKE 'ex%' THEN SUBSTRING(LTRIM(RTRIM(r.Barcode)), 3, 100)
                         ELSE LTRIM(RTRIM(r.Barcode)) END AS Raw) s
CROSS APPLY (SELECT CASE WHEN s.Raw = '' OR s.Raw LIKE '%[^0-9]%' THEN NULL
                         WHEN LEN(s.Raw) = 8  THEN s.Raw
                         WHEN LEN(s.Raw) = 11 THEN '00' + s.Raw
                         WHEN LEN(s.Raw) = 12 THEN '0' + s.Raw
                         WHEN LEN(s.Raw) = 13 THEN s.Raw
                         WHEN LEN(s.Raw) = 14 AND s.Raw LIKE '0%' THEN RIGHT(s.Raw, 13)
                    END AS KeyValue) k
WHERE r.Source = @source;
"@

$connection = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
$connection.Open()
$transaction = $connection.BeginTransaction()
try {
    $removed = 0
    foreach ($s in $sources) {
        $delete = $connection.CreateCommand()
        $delete.Transaction = $transaction
        $delete.CommandTimeout = 600
        $delete.CommandText = 'DELETE FROM dbo.ItemReference WHERE Source = @source;'
        [void] $delete.Parameters.AddWithValue('@source', $s)
        $removed += $delete.ExecuteNonQuery()
    }

    $bulk = New-Object System.Data.SqlClient.SqlBulkCopy($connection, [System.Data.SqlClient.SqlBulkCopyOptions]::CheckConstraints, $transaction)
    $bulk.DestinationTableName = 'dbo.ItemReference'
    $bulk.BatchSize = 5000
    $bulk.BulkCopyTimeout = 600
    foreach ($c in $table.Columns) { [void] $bulk.ColumnMappings.Add($c.ColumnName, $c.ColumnName) }
    $bulk.WriteToServer($table)

    foreach ($s in $sources) {
        $keys = $connection.CreateCommand()
        $keys.Transaction = $transaction
        $keys.CommandTimeout = 600
        $keys.CommandText = $fillKeys
        [void] $keys.Parameters.AddWithValue('@source', $s)
        [void] $keys.ExecuteNonQuery()
    }

    $transaction.Commit()
    Write-Host ("Replaced {0} old rows with {1} for {2}." -f $removed, $table.Rows.Count, (($sources | Sort-Object) -join ', ')) -ForegroundColor Green
}
catch {
    $transaction.Rollback()
    throw
}
finally {
    $connection.Close()
}
