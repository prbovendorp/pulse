# Validação do piloto — 03/12/2026


## Pulse 0.4.2 — monitores e recordes em segundo plano

- Seleção do monitor com retorno à tela principal quando a tela escolhida estiver ausente. Verificadas as origens das telas disponíveis e a seleção de monitor ausente; cenários de desconexão física e DPI misto ainda precisam de validação nas máquinas do piloto.
- Início na bandeja e operação sem overlay, preservando os recordes e pausando FPS/frametime quando não há interface visível.
- Máximas de temperatura, frequência, potência do pacote/placa e RAM/VRAM por componente, com instante da leitura. Testados empates, leituras inválidas, sensores ausentes, isolamento de GPUs, persistência e retenção de picos entre consultas.
- Sinal térmico explícito e primeira detecção persistente, separados do estado atual. Testados sinais positivos, negativos e indisponíveis, limites de potência distintos de proteção térmica e retenção de sinal transitório. Leitura NVIDIA validada sem provocar aquecimento; não foi realizado teste de carga térmica.
- Corrigido Ctrl+Alt+F10: Alt substitui o modificador Shift incorreto. Testado o registro da combinação e o conflito entre registros.
- Configurações renderizadas nos temas claro/escuro; `scripts/build.ps1` e `scripts/check.ps1` aprovados. Instalador único mantém o AppId, o destino e os identificadores internos. Instalação elevada não executada durante os testes.


## Pulse 0.4.1 — animação de frametime a 30 FPS

- Desenho independente da consulta de sensores, com cache do fundo/textos e reaproveitamento da superfície. Curva avança pelo tempo monotônico entre pacotes; mantém valores e picos reais com buffer visual de 250 ms (apresentações) e 600 ms (vídeo).
- Teste da janela nativa mediu aproximadamente 30 FPS, incluindo `UpdateLayeredWindow`. Verificados pixels em movimento entre consultas, preservação dos dados acima do gráfico, reaproveitamento do bitmap, troca de fonte, expiração e limpeza do texto/alfa. Timers param ao ocultar, passar o mouse ou desligar o gráfico; prévia também para ao ocultar configurações.
- Coleta de hardware e gravação das máximas mantêm seus intervalos anteriores. Instalador 0.4.1 mantém AppId, destino e preferências da versão 0.4.0. Instalação elevada não executada durante os testes.

## Pulse 0.4 — interface e frametime

- Implementada identidade Pulse com cardiograma estático, navegação lateral, cartões, prévia do renderizador real e temas claro/escuro. Interface segue WinForms nativo, sem runtime web adicional.
- Uso real de CPU/GPU lido nesta máquina: aproximadamente 12,45% e 4% na amostra inicial. Cada GPU mantém seu percentual independente, como primeiro valor da linha. Ausência de sensores permanece explícita.
- Recordes de temperatura testados para criação, substituição por valor maior, preservação do horário em empate, sensores inválidos, isolamento CPU/GPU e persistência. Amostrador retém picos mesmo se o cliente só consultar após a temperatura cair. Preferências antigas sem campos novos carregam sem perder apelidos, intervalo ou opacidade.
- Gráfico de dez segundos em magenta testado com picos breves, redução limitada a 200 pontos, expiração, mudança de processo e prioridade do vídeo. FPS aumentado mais 10%; hover com largura/altura ampliadas em 10%, sem hooks adicionais. Quadro não é redesenhado enquanto o overlay está oculto/transparente; a saída do hover restaura dados atuais.
- Chromium real em perfil isolado: vídeo a aproximadamente 29,2 FPS, frametime mediano de 33,30 ms. Fullscreen, pausa e remoção passaram. O teste usa uma porta nativa simulada somente no navegador de teste; protocolo Native Messaging/pipe é testado separadamente. Perfil, ponte e serviço do usuário são preservados.
- Instalador único 0.4 conserva o AppId e destino da 0.3; troca marca/atalhos e prepara integração do usuário original. Instalação/atualização elevada ainda não executada nesta máquina durante as verificações.

## Nomes editáveis e frequências das memórias

- Nomes de CPU, RAM, GPU e VRAM editáveis, com persistência em arquivo separado de teste. Releitura confirma o token do coletor, preserva apelidos e restauração remove as personalizações. Controles reais e composição das linhas foram verificados.
- Coletor revisão 3 testado em pipe temporário: releitura de hardware, intervalos de 500/5000 ms e frequências válidas ou indisponíveis. As 18 verificações de integração passaram, além dos grupos de navegador, layout, cores, transparência e configurações.
- Leitura real nesta máquina: RAM configurada em 4800 MT/s e clock da VRAM da RTX 3060 Laptop próximo de 7001 MHz. RAM usa inventário de configuração, não amostragem contínua de clock; VRAM usa sensor de clock e não taxa efetiva de GDDR. Layout testado também com dados ausentes e várias GPUs simuladas.

## Instalador único

- Instalador Windows 11 x64 versão 0.3.0 compilado com Inno Setup 6.7.3. Destino fixo em Arquivos de Programas, pasta Prbov; serviço em Collector, atalho no menu Iniciar e abertura da interface como usuário original.
- Inclui runtime, coletor, PresentMon, instalador oficial PawnIO opcional, extensão e licenças. O fluxo elevado prepara/atualiza o serviço; a execução normal do overlay permanece sem privilégios. Extensão continua com carregamento manual.
- Compilação e testes do coletor e interface foram executados; o instalador completo não foi instalado/desinstalado nesta máquina, para preservar o serviço e o acesso remoto existentes. Esse teste elevado permanece para o piloto do usuário.

## Transparência ao passar o mouse e instalação assistida

- Implementado alfa global zero ao entrar na área arredondada e restauração ao sair. Janela/bounds permanecem vivos para permitir a restauração mesmo totalmente invisível. Testes verificaram centro, cantos vazios, fora do painel, coordenadas negativas, timer real com cursor controlado, atualização de dados durante hover e desativação da opção.
- Timer de 100 ms ativo somente com overlay visível e opção habilitada. Cursor parado no mesmo estado não provoca nova composição por hover. Não há hook global nem animação/fade contínuo.
- Assistente de extensão detecta instalações comuns de Chrome/Edge e abre exclusivamente a página interna de extensões no executável correspondente. Oferece copiar o caminho e abrir a pasta. Carregar a extensão local e aceitar permissões continua sendo ação do usuário; nenhuma política de instalação ou perfil é alterado.
- Compilação e testes automatizados aprovados. A instalação real no perfil do usuário continua dependendo da conclusão no navegador.

## Configurações, múltiplas GPUs e comentários

- Atualização configurável de 0,5 s a 5 s. O amostrador de sensores foi separado do atendimento do pipe, com teste de temporização e de mudança de intervalo sem esperar o período anterior.
- Instância temporária real do coletor testada em pipe isolado, sem tocar no serviço instalado: leituras individuais de todas as GPUs detectadas, revisão do coletor e intervalos de 500 ms e 5000 ms aprovados. Foram 16 verificações do protocolo/FPS/sensores, além dos grupos de testes de navegador, layout e configurações.
- Layout de duas GPUs com VRAM independente, GPU ausente, título, nomes dos componentes e escala aprovados com amostras simuladas. Esta máquina expôs uma GPU no teste sem privilégios; a verificação de duas GPUs físicas depende de outra máquina/driver.
- Controles reais das configurações testados para intervalo mínimo/máximo, título e seleção de várias GPUs. A janela foi renderizada em claro e escuro para inspeção. Prévia com título e componentes em `artifacts/configuration-preview.png`.
- Lembretes restritos a comentários, com auditoria de frequência e verificação de ausência do endereço nos controles da interface. A instalação forçada da extensão não faz parte desta versão.
- O executável inclui o novo coletor, mas a atualização do serviço elevado precisa ser concluída pelo usuário em **Sistema → Instalar / atualizar coletor**. A interface detecta a revisão antiga e mostra esse aviso.

## FPS de vídeo e navegador

- Implementada extensão Manifest V3 para Chrome/Edge, com prioridade para o vídeo visível na aba ativa, inclusive em iframe/fullscreen. Se houver vários, prioriza fullscreen, reprodução e maior área. Vídeo pausado mostra 0; sem vídeo usa apresentação do navegador.
- Testes JavaScript verificaram contagem, pausa, remoção, aba oculta, troca de aba e seleção de iframe. Testes C# verificaram expiração, perfis, prioridade de vídeo, limites do protocolo, desligamento e resolução da árvore de processos.
- O executável autocontido real foi testado em modo Native Messaging, recebendo stdin binário e entregando a leitura pelo pipe do mesmo usuário, sem janela ou elevação.
- Teste de ponta a ponta aprovado em Chrome for Testing 159, perfil isolado: vídeo de canvas a 30 FPS produziu aproximadamente 29,9 FPS no pipe; continuou em fullscreen; pausa entregou 0; remoção sinalizou ausência de vídeo. Foi corrigido o reconhecimento do processo intermediário usado pelo Chromium no Windows para iniciar hosts nativos.
- A ponte é registrada em HKCU para Chrome e Edge. O serviço instalado e o driver não foram alterados. A página de extensões do perfil real do usuário ainda precisa carregar a pasta preparada; depois disso será possível validar o YouTube real. Edge real, múltiplas janelas/perfis e consumo do conjunto precisam de validação adicional.
- A extensão não calcula o FPS do arquivo a partir de metadados: mede quadros enviados ao compositor por tempo real, respeitando limitações do navegador/tela. Sem vídeo, a apresentação do processo de GPU pode incluir outras abas/janelas do mesmo navegador. Vídeo em shadow DOM fechado e páginas sem acesso ao content script são limitações conhecidas.

## Atualização de aparência

### Correção da sobreposição

Foi observado que a janela visível do piloto havia perdido o bit nativo WS_EX_TOPMOST. O overlay agora declara esse estilo explicitamente, restaura a prioridade depois de atualizar a superfície translúcida e ao ser mostrado, e a reafirma no timer existente mesmo enquanto o coletor não responde. Isso usa SWP_NOACTIVATE para preservar o foco do aplicativo em uso. Testes cobrem ocultar/mostrar, sensores ausentes e recuperação depois de uma despromoção nativa proposital.

### Bahnschrift e valor do FPS

Bahnschrift definida como padrão. O rótulo FPS continua no tamanho normal, com apenas o valor 23% maior e alinhado pela linha de base. Foram verificadas as cores nos limites 30, 60 e 120, valores indisponíveis/inválidos, arredondamento da leitura exibida e os pixels efetivamente desenhados em vermelho, amarelo, verde e azul. `artifacts/fps-colors.png` mostra exemplos simulados do renderizador real. As cores dos demais rótulos foram preservadas.

- Cinco fontes do Windows comparadas no renderizador real do overlay e disponíveis nas configurações.
- Fundo arredondado com alfa por pixel: 55% de opacidade por padrão, configurável de 20% a 85%. Texto permanece opaco.
- Testes verificaram cantos com alfa zero, opacidades de 25%, 55% e 80%, texto opaco nas cinco linhas e escala de desenho a 144 DPI.
- O teste nativo mostrou, atualizou e ocultou a janela com as cinco fontes, verificando o sucesso de `UpdateLayeredWindow`, inclusive com sensores indisponíveis.
- Prévia `artifacts/font-options.png` usa os mesmos pixels de desenho do aplicativo, sobre um fundo ilustrativo, com valores simulados.
- Serviço e driver já instalados pelo usuário não foram alterados por esta atualização de aparência.

## Confirmado

- Compilação Release autocontida para Windows x64, com avisos tratados como erros.
- 13 verificações do cálculo de FPS, isolamento entre PIDs/cadeias, expiração, protocolo e conexão real via Named Pipe.
- Teste de desenho das cinco linhas, sensores ausentes e estilos nativos (topmost, transparência, passagem de cliques, ausência de ativação e botão na barra de tarefas).
- Inspeção visual da janela de configurações e teste de minimizar: janela recolhida e processo continuou ativo.
- Logo monitor/pulso gerada em PNG, SVG editável e ICO com sete resoluções.
- RAM, temperatura/frequência de GPU e VRAM lidas de verdade no i7-12700H / RTX 3060 Laptop / aproximadamente 32 GB.
- Instalador PawnIO incluído tem assinatura Authenticode válida; hashes de PawnIO e PresentMon são verificados pelo build.

## Limites desta validação

- Não foi instalado serviço nem driver nesta máquina. O coletor foi iniciado temporariamente sem privilégios e encerrado após os testes.
- PawnIO não está instalado; temperatura e frequência da CPU ficaram indisponíveis. O piloto detecta essa ausência e oferece o instalador durante a configuração elevada.
- A captura real do PresentMon encerrou sem privilégios. Testes de cálculo usam apresentações sintéticas; FPS real ainda depende do teste com o serviço instalado.
- `artifacts/overlay-preview.png` demonstra o desenho com números simulados; não é uma captura de telemetria real.
- O teste de minimizar confirmou que a janela deixou de ser utilizável como janela aberta; seleção dos itens da bandeja, passagem de cliques sobre outros aplicativos e atalho precisam da validação interativa completa.
- Instalação/atualização/remoção, inicialização com Windows, AnyDesk, suspensão/retomada, múltiplos monitores/DPI e as outras máquinas ainda precisam de teste.

## Consumo preliminar

Amostra de aproximadamente dez segundos após aquecimento, sem coleta de FPS bem-sucedida:

| Processo | Memória residente aproximada | Tempo de CPU no intervalo |
|---|---:|---:|
| Interface | 80 MB | 0,07 s |
| Coletor temporário | 70 MB | abaixo da resolução mostrada na amostra |

Os valores não representam o consumo final com CPU e FPS completos. O conjunto ficou próximo de 150 MB nesta amostra; esse é o ponto de partida para avaliar a meta de leveza com o usuário. O executável autocontido fica próximo de 90 MB por incluir runtime e pacote do serviço.

## Próximo teste no piloto

Abrir `artifacts/app/Pulso.exe` como usuário comum, usar **Configurar coletor**, instalar PawnIO se desejado e conferir sensores e FPS em um aplicativo gráfico. Comparar CPU/temperatura com outra ferramenta e o clock com o Gerenciador de Tarefas. Validar AnyDesk e medir consumo com FPS ligado/desligado. O clock médio atual é provisório e não promete equivalência ao valor único do Gerenciador de Tarefas.
