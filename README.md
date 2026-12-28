# BateriaControle

Widget para Windows que mostra a bateria dos periféricos, com ícone na bandeja e avisos de bateria baixa.

| Aparelho | O que mostra |
| --- | --- |
| Controle GameSir Nova Lite | Porcentagem no cabo e tempo até 100%; sem fio, uma estimativa pelo uso |
| Fones Bluetooth | Porcentagem; com Google Fast Pair, também os lados e a case |
| iPhone / iPad no cabo | Porcentagem (exige o Node.js, o app Dispositivos Apple e "Confiar" no aparelho) |
| Haylou Watch 4S | Porcentagem, quando não está conectado ao celular |

## Compilar

No Windows, execute `compilar.bat`. Ele usa o compilador do .NET Framework 4 e gera o `BateriaControle.exe`.
Mantenha o `iphone-bateria.js` na mesma pasta do `.exe`.

## Testar

`BateriaControle.exe --teste <pasta>` grava `teste.txt` e `teste.png` na pasta indicada.

## Créditos

O comando de leitura do GameSir foi documentado por Victor Fontenelle (MIT): <https://github.com/victorfontenelle/mouse-battery-tray>
