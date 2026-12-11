"""Fuente editable del informe. Ejecutar con Python y reportlab instalados."""
from pathlib import Path
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib import colors
from reportlab.lib.enums import TA_LEFT
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm

ROOT=Path(__file__).resolve().parent
pdfmetrics.registerFont(TTFont('Calibri','C:/Windows/Fonts/calibri.ttf'))
pdfmetrics.registerFont(TTFont('CalibriBold','C:/Windows/Fonts/calibrib.ttf'))
pdfmetrics.registerFontFamily('Calibri',normal='Calibri',bold='CalibriBold',italic='Calibri',boldItalic='CalibriBold')
ink=colors.HexColor('#252A28');accent=colors.HexColor('#365D51');muted=colors.HexColor('#626966')
styles={
 'title':ParagraphStyle('title',fontName='CalibriBold',fontSize=24,leading=29,textColor=ink,spaceAfter=16),
 'head':ParagraphStyle('head',fontName='CalibriBold',fontSize=15,leading=19,textColor=accent,spaceBefore=14,spaceAfter=8,keepWithNext=True),
 'body':ParagraphStyle('body',fontName='Calibri',fontSize=11.5,leading=16,textColor=ink,spaceAfter=9),
 'note':ParagraphStyle('note',fontName='Calibri',fontSize=9.5,leading=13,textColor=muted,spaceAfter=8),
}
story=[]
def p(s,style='body'):story.append(Paragraph(s,styles[style]))
def h(s):p(s,'head')
def table(rows,widths):
 data=[[Paragraph(c,styles['body']) for c in row] for row in rows]
 t=Table(data,colWidths=widths,repeatRows=1,hAlign='LEFT')
 t.setStyle(TableStyle([('VALIGN',(0,0),(-1,-1),'TOP'),('LEFTPADDING',(0,0),(-1,-1),0),('RIGHTPADDING',(0,0),(-1,-1),12),('TOPPADDING',(0,0),(-1,-1),6),('BOTTOMPADDING',(0,0),(-1,-1),6),('LINEBELOW',(0,0),(-1,0),.6,accent)]))
 story.append(t)
def page():story.append(PageBreak())

p('Bosque Sonoro','title')
p('Memoria técnica y revisión de integración','head')
p('Trabajo práctico de audio · Unity y Wwise · Revisión del 11 de diciembre de 2026','note')
p('El proyecto propone un recorrido en primera persona por un bosque, un río, una cueva y un cañón desértico. La escena sirve para demostrar cambios de superficie, control del sonido por parámetros de juego y variaciones de ambiente según el espacio.')
h('Alcance de esta revisión')
p('Se comparó el commit base b3bbf19 con los cinco commits de Mauro Nahuel Uriarte del 9 de diciembre, hasta ce37baa. La consulta al remoto confirmó que origin/main coincide con ese último commit. También se revisaron los cambios locales de arena y el proyecto Wwise abierto en la PC.')
p('<b>Estado de integración:</b> los retoques visuales de Mauro están en el repo, pero su lógica de audio y los bancos fueron reemplazados localmente al copiar la versión de arena desde una copia anterior. El historial conserva su versión. No hay todavía una versión unificada validada de ambas implementaciones.')
h('Dos copias de Unity')
table([
 ['<b>Copia</b>','<b>Contenido comprobado</b>'],
 ['Carpeta de trabajo original','Unity abierto en Documents/Codex/2026-12-04/hj/outputs/TP1-Escena-Unity. Aquí se probaron los pasos de arena. No contiene los commits visuales de Mauro.'],
 ['Repositorio para GitHub','F:/Grafica2_Cerebro/TPFinal_Sonido. HEAD: ce37baa. Contiene la escena y los retoques de Mauro, más cambios locales de arena aún sin commit.'],
],[52*mm,114*mm])
p('La revisión del trabajo de Mauro fue estática: historial, scripts, escena serializada y metadatos de bancos. Las pruebas de reproducción citadas corresponden a la copia de arena abierta en Unity, no a la combinación final del repo.','note')

page()
p('Audio interactivo implementado','title')
p('La lógica de Unity comunica superficies, velocidad, vida, cansancio y recinto al motor de audio de Wwise. El banco utilizado por la integración se llama TP1_Unity.')
table([
 ['<b>Control</b>','<b>Función y alcance</b>'],
 ['Footstep_Type','Switch de superficie: Grass, Gravel, Water, Boots y Sand. La incorporación de Sand distingue el suelo de arena de las lajas y ruinas del desierto.'],
 ['PlayerSpeed','RTPC de la versión de arena: velocidad real del CharacterController, rango 0–6 m/s. Controla la cadencia de todos los pisos y el volumen sólo de Sand.'],
 ['Health y Cansancio_Jugador','Parámetros existentes para heridas y esfuerzo. La stamina alimenta gradualmente el cansancio; el sprint dura 20 s desde una barra completa.'],
 ['DistanceToRiver y Recinto','Distancia al río y estado Exterior/Cueva. La versión de Mauro cambia el modo de gestionar los ambientes; esa diferencia se detalla en la página siguiente.'],
],[52*mm,114*mm])
h('Tratamiento del sonido de arena')
p('Sound Arena.wav dura 6,16 s. Se prepararon seis recortes mono de aproximadamente 0,42–0,47 s, con fades de 12 ms. Son variantes tomadas de una misma grabación, no seis grabaciones independientes.')
p('Los contenedores Sand de ambos pies usan selección aleatoria en modo Shuffle, exclusión de los dos últimos elementos dentro de cada contenedor y variación de pitch de ±65 cents y de volumen de ±1,5 dB.')
table([
 ['<b>Al caminar → al correr</b>','<b>Valores configurados</b>'],
 ['Cadencia: todos los pisos','Intervalo de 0,5 s a 0,3 s, mediante Footsteps_Auto.'],
 ['Volumen: sólo arena','Curva de −2 dB a +1 dB. Diferencia de 3 dB; se combina con el ajuste base y la randomización.'],
],[80*mm,86*mm])
p('La barra se recupera en 10 s tras una espera de 1,5 s. Si se agota, exige recuperar el 25 % para habilitar nuevamente el sprint. No se añadió un ambiente desértico a partir de la grabación de pisadas.','note')

page()
p('Aportes de Mauro','title')
h('Escena, iluminación y lectura del recorrido')
p('El historial registra luz de atardecer, ajustes de shaders y pasto, partículas por zona, sondas de reflexión y un volumen específico para la cueva. ZoneAtmosphere combina niebla, iluminación ambiental y emisión de partículas según la posición del jugador.')
p('También se incorporaron LanternFlicker, materiales y shader de texto para los carteles, ajustes de sus paneles y una linterna más potente. Los commits incluyen cambios de build settings, configuración de render móvil y metadatos del plugin de Wwise. Se confirmó su presencia en archivos; no se hizo una evaluación visual en ejecución de esa versión.')
h('Cambios de audio confirmados')
p('<b>Sí hubo cambios relacionados con Wwise.</b> El commit 2a3ae81 modifica ForestExplorer.cs, Init.bnk, TP1_Unity.bnk y los metadatos asociados. Los metadatos de ce37baa incluyen Velocidad_Jugador, que no estaba en la versión base.')
p('En su código, los ambientes de bosque, río y cueva se inician sobre un GameObject propio llamado Ambientes. Unity deja de cortarlos al cruzar de zona y delega la mezcla al estado Recinto. Al entrar al desierto, una rampa entre X = −35 y X = −60 reduce la salida del objeto de ambientes.')
p('Los comentarios del código describen una transición de recinto de 2 s y una reducción del bosque y río de −12 dB con filtro low-pass dentro de la cueva. Sin los Work Units originales de Mauro, esos valores son una descripción de su implementación, no una configuración editable verificada por esta revisión.')
h('Dos parámetros para la misma función')
p('Mauro usa <b>Velocidad_Jugador</b> para acortar el pulso de las pisadas; su comentario indica 0,5 s caminando y 0,33 s corriendo. La incorporación posterior de arena usa <b>PlayerSpeed</b> con 0,5 s y 0,3 s. El Wwise abierto actualmente contiene PlayerSpeed, pero no Velocidad_Jugador.')
p('Por lo tanto, no basta con restaurar su script: hay que coordinar el parámetro del código con el del banco y evitar dos curvas simultáneas sobre la misma propiedad de cadencia.','note')

page()
p('Resultados y próximos pasos','title')
h('Qué se verificó')
p('En la copia de arena, Unity y Wwise confirmaron el switch Sand con su ID nativo. PlayerSpeed registró 3,10 m/s caminando y 5,70 m/s corriendo. Una prueba sobre una laja resolvió Gravel. Las capturas de salida contienen señal y la generación del banco terminó sin warnings ni errores; la consola de Unity también quedó sin errores.')
h('Qué impide cerrar la integración')
p('La copia local del repo conserva la escena de Mauro, pero ForestExplorer.cs y los bancos tienen cambios sin commit provenientes de la versión de arena. Este reemplazo ocurrió durante la transferencia anterior de esos cambios. Sus originales permanecen en Git y no fueron borrados del historial.')
p('Además, Assets/WwiseSettings.xml del repo apunta a carpetas de la PC de Mauro: F:/Estudio/UADE/... y E:/Wwise/.... En esta PC el proyecto activo está en F:/Sonido/TP1-Sonido. El editable se mantiene por separado en MauroUr/TP1-Sonido, rama audio/arena. Unity contiene sólo la integración y los bancos generados.')
h('Orden propuesto para reconciliar')
p('<b>1.</b> Conservar la escena y los retoques visuales de Mauro. Integrar los cambios de Sand en su controlador, sin perder su objeto de ambientes ni el desvanecimiento hacia el desierto.')
p('<b>2.</b> Elegir un único RTPC de velocidad. Mantener la decisión aprobada: ritmo variable para todos los pisos; volumen dependiente de velocidad y randomización nueva sólo para arena.')
p('<b>3.</b> Integrar y probar los cambios de origin/main del repo MauroUr/TP1-Sonido con la rama audio/arena, incluida la mezcla por Recinto. Conservar los bancos históricos como referencia, sin tratarlos como fuente editable equivalente.')
p('<b>4.</b> Regenerar el banco desde el proyecto reconciliado y probar bosque → río → cueva → desierto, ida y vuelta; caminar, correr, detenerse y alternar arena/piedra. Recién entonces crear el commit final.')
h('Evidencias de la revisión')
p('Git: b3bbf19 → c1996b5 → cbaf2d9 → 32afe86 → 2a3ae81 → ce37baa. Archivos clave: ForestExplorer.cs, ZoneAtmosphere.cs, PulidoVisual.cs, ArreglosRecorrido.cs, WwiseSettings.xml y SoundbanksInfo.json. Pruebas previas: Verificacion/Arena.txt y capturas Arena-Caminar.wav / Arena-Correr.wav.','note')
p('No se validó un ejecutable standalone ni la escena de Mauro con la versión reconciliada de audio. Esta memoria identifica lo implementado y lo pendiente; no certifica una entrega final integrada.','note')

def footer(c,doc):
 c.setFont('Calibri',9.5);c.setFillColor(muted)
 c.drawString(22*mm,15*mm,'Bosque Sonoro · Revisión técnica · 11/12/2026')
 c.drawRightString(A4[0]-22*mm,15*mm,str(doc.page))
doc=SimpleDocTemplate(str(ROOT/'Bosque-Sonoro-Memoria-y-Revision.pdf'),pagesize=A4,leftMargin=22*mm,rightMargin=22*mm,topMargin=21*mm,bottomMargin=24*mm,title='Bosque Sonoro — Memoria técnica y revisión de integración',author='TP de audio')
doc.build(story,onFirstPage=footer,onLaterPages=footer)
print(ROOT/'Bosque-Sonoro-Memoria-y-Revision.pdf')
