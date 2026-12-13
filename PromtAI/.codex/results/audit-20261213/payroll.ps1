$ErrorActionPreference = "Stop"
foreach ($assembly in "Domain","Contract","Application") {
  [void][System.Reflection.Assembly]::LoadFrom((Resolve-Path "BE/src/API/bin/Debug/net10.0/OnePortal.$assembly.dll").Path)
}
$rule = [OnePortal.Domain.Entities.Hrm.HrmStatutoryRule]::new()
$brackets = [OnePortal.Contract.Services.V1.Hrm.Insurance.TaxBracket[]]@()
$estimate = [OnePortal.Contract.Services.V1.Hrm.Payroll.PayEstimateInput]::new([DateOnly]::new(2026,12,5),17600000,0,22,22,1,0,"Flat10",0,2,1)
foreach($start in 20,23){
  $finish=($start+2)%24
  $hours=[OnePortal.Application.Services.Hrm.HrmPayrollCalculator]::WeightedOvertimeHours([TimeOnly]::new($start,0),[TimeOnly]::new($finish,0),$false,$false,$false)
  $value=[OnePortal.Application.Services.Hrm.HrmPayrollCalculator]::Calculate($rule,$brackets,$estimate,$hours,8,0,0,$false)
  "start=$start end=$finish weighted=$hours overtimePay=$($value.OvertimePay) gross=$($value.Gross) netPositive=$($value.Net -gt 0)"
}
