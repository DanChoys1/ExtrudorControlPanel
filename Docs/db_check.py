import psycopg2

conn = psycopg2.connect(host='localhost', port=5432, dbname='Extrusion', user='postgres', password='123')
cur = conn.cursor()
for q in ['SELECT id, name FROM "Scenario" ORDER BY id',
          'SELECT id, brand FROM "Extruder" ORDER BY id',
          'SELECT id, type FROM "Film" ORDER BY id',
          'SELECT id, name FROM "Polymer" ORDER BY id']:
    cur.execute(q)
    print(q, '->', cur.fetchall())
conn.close()
