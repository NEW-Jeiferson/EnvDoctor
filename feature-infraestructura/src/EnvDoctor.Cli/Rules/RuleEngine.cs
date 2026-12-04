/// <summary>Ejecuta las comprobaciones. El fallo de una no detiene a las demás.</summary>
public sealed class RuleEngine(IEnumerable<ICheck> checks)
{
    public IReadOnlyList<Finding> Run(CheckContext context)
    {
        var findings = new List<Finding>();
        foreach (var check in checks)
        {
            try
            {
                findings.AddRange(check.Run(context));
            }
            catch (Exception e)
            {
                // Solo el tipo de error: el mensaje podría incluir contenido del proyecto.
                findings.Add(new Finding("RULE001", Severity.Info, "escaneo",
                    $"No se pudo completar la comprobación {check.GetType().Name} ({e.GetType().Name})."));
            }
        }
        return findings;
    }
}
