# Componentes de terceiros

A licença MIT em `LICENSE` cobre o código original do Pulse. Ela não substitui as licenças das dependências, do runtime ou do driver. Os componentes abaixo são distribuídos sem alterações no seu código.

| Componente | Versão | Licença e origem |
|---|---|---|
| LibreHardwareMonitorLib | 0.9.6 | MPL-2.0 — [projeto](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) |
| BlackSharp.Core | 1.0.7 | MPL-2.0 — [projeto](https://github.com/Blacktempel/BlackSharp) |
| DiskInfoToolkit | 1.1.2 | MPL-2.0 — [projeto](https://github.com/Blacktempel/DiskInfoToolkit) |
| RAMSPDToolkit-NDD | 1.4.2 | MPL-2.0 — [projeto](https://github.com/Blacktempel/RAMSPDToolkit) |
| PresentMon | 2.3.1 | MIT — [fonte da versão](https://github.com/GameTechDev/PresentMon/tree/v2.3.1) |
| PawnIO, driver/utilitários | 2.1.0 | GPL-2.0 ou posterior, com a exceção de integração do autor — [fonte da versão](https://github.com/namazso/PawnIO/tree/2.1.0) |
| PawnIO.Modules | 0.1.6 | LGPL-2.1 — [fonte da versão](https://github.com/namazso/PawnIO.Modules/tree/0.1.6) |
| .NET, Windows Forms e demais pacotes | Versões em `licenses/NuGet-NOTICES.txt` | Avisos e licenças originais em `licenses` |

O instalador oficial PawnIO incluído corresponde à versão 2.1.0, publicado em [PawnIO.Setup](https://github.com/namazso/PawnIO.Setup/releases/tag/2.1.0). O build confere seu SHA-256 e assinatura. A instalação do driver é opcional e separada da execução da interface.

## Obter o código-fonte correspondente

As [Releases do Pulse](https://github.com/prbovendorp/pulse/releases) oferecem, junto ao instalador, `Pulse-0.4.1-third-party-sources.zip`. Esse arquivo contém os snapshots dos componentes MPL/GPL/LGPL indicados acima, incluindo os submódulos necessários presentes nos repositórios. Os arquivos de licença, avisos e instruções de compilação de cada projeto são preservados. O manifesto [third-party-sources.json](third-party-sources.json) fixa os commits, obtidos dos metadados NuGet ou das tags oficiais, para identificar a fonte correspondente.

Também é possível obter os snapshots diretamente pelos links dos projetos. Para gerar o arquivo de fontes a partir deste repositório:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/prepare-release-sources.ps1
```

Os projetos de terceiros têm ambientes e instruções de compilação próprios. Consulte seus arquivos README/CMake/projeto no pacote de fontes. A reconstrução do driver não depende de nem inclui chaves privadas de assinatura do distribuidor original.

O Pulse utiliza bibliotecas gerenciadas separadas e não modifica esses componentes. Ao redistribuir o instalador ou uma versão derivada, mantenha os avisos e observe também as condições das licenças dos componentes utilizados.
