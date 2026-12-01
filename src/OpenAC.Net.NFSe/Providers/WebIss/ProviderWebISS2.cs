// ***********************************************************************
// Assembly         : OpenAC.Net.NFSe
// Author           : Rafael Dias
// Created          : 12-24-2017
//
// Last Modified By : Rafael Dias
// Last Modified On : 07-11-2018
// ***********************************************************************
// <copyright file="ProviderWebIss2.cs" company="OpenAC .Net">
//		        		   The MIT License (MIT)
//	     		Copyright (c) 2014 - 2024 Projeto OpenAC .Net
//
//	 Permission is hereby granted, free of charge, to any person obtaining
// a copy of this software and associated documentation files (the "Software"),
// to deal in the Software without restriction, including without limitation
// the rights to use, copy, modify, merge, publish, distribute, sublicense,
// and/or sell copies of the Software, and to permit persons to whom the
// Software is furnished to do so, subject to the following conditions:
//	 The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
//	 THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
// MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.
// IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM,
// DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE,
// ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
// DEALINGS IN THE SOFTWARE.
// </copyright>
// <summary></summary>
// ***********************************************************************

using OpenAC.Net.Core.Extensions;
using OpenAC.Net.DFe.Core.Serializer;
using OpenAC.Net.NFSe.Commom.Interface;
using OpenAC.Net.NFSe.Commom.Model;
using OpenAC.Net.NFSe.Commom.Types;
using OpenAC.Net.NFSe.Configuracao;
using OpenAC.Net.NFSe.Nota;
using System;
using System.Linq;
using System.Xml.Linq;

namespace OpenAC.Net.NFSe.Providers;

// ReSharper disable once InconsistentNaming
internal sealed class ProviderWebIss2 : ProviderABRASF202
{
    #region Constructors

    public ProviderWebIss2(ConfigNFSe config, OpenMunicipioNFSe municipio) : base(config, municipio)
    {
        Name = "WebISS2";
        Versao = VersaoNFSe.ve202;
    }

    #endregion Constructors

    #region Methods

    protected override XElement WriteServicosRps(NotaServico nota)
    {
        var servico = new XElement("Servico");

        servico.Add(WriteValoresRps(nota));

        servico.AddChild(AddTag(TipoCampo.Int, "", "IssRetido", 1, 1, Ocorrencia.Obrigatoria, nota.Servico.Valores.IssRetido == SituacaoTributaria.Retencao ? 1 : 2));

        if (nota.Servico.ResponsavelRetencao.HasValue)
            servico.AddChild(AddTag(TipoCampo.Int, "", "ResponsavelRetencao", 1, 1, Ocorrencia.NaoObrigatoria, (int)nota.Servico.ResponsavelRetencao + 1));

        servico.AddChild(AddTag(TipoCampo.Str, "", "ItemListaServico", 1, 5, Ocorrencia.Obrigatoria, nota.Servico.ItemListaServico));
        servico.AddChild(AddTag(TipoCampo.Str, "", "CodigoCnae", 1, 7, Ocorrencia.NaoObrigatoria, nota.Servico.CodigoCnae));
        servico.AddChild(AddTag(TipoCampo.Str, "", "CodigoTributacaoMunicipio", 1, 20, Ocorrencia.NaoObrigatoria, nota.Servico.CodigoTributacaoMunicipio));
        servico.AddChild(AddTag(TipoCampo.Str, "", "CodigoNbs", 1, 20, Ocorrencia.NaoObrigatoria, nota.Servico.CodigoNbs));
        servico.AddChild(AddTag(TipoCampo.Str, "", "Discriminacao", 1, 2000, Ocorrencia.Obrigatoria, nota.Servico.Discriminacao));
        servico.AddChild(AddTag(TipoCampo.Str, "", "CodigoMunicipio", 1, 20, Ocorrencia.Obrigatoria, nota.Servico.CodigoMunicipio));
        servico.AddChild(AddTag(TipoCampo.Int, "", "CodigoPais", 4, 4, Ocorrencia.MaiorQueZero, nota.Servico.CodigoPais));
        servico.AddChild(AddTag(TipoCampo.Int, "", "ExigibilidadeISS", 1, 1, Ocorrencia.Obrigatoria, (int)nota.Servico.ExigibilidadeIss + 1));
        servico.AddChild(AddTag(TipoCampo.Int, "", "MunicipioIncidencia", 7, 7, Ocorrencia.MaiorQueZero, nota.Servico.MunicipioIncidencia));
        servico.AddChild(AddTag(TipoCampo.Str, "", "NumeroProcesso", 1, 30, Ocorrencia.NaoObrigatoria, nota.Servico.NumeroProcesso));

        return servico;
    }

    protected override XElement? WriteTomadorRps(NotaServico nota)
    {
        var tomador = base.WriteTomadorRps(nota);
        if (tomador == null) return null;

        tomador.Element("IdentificacaoTomador")?.AddChild(AddTag(TipoCampo.Str, "", "InscricaoEstadual", 1, 20, Ocorrencia.NaoObrigatoria, nota.Tomador.InscricaoEstadual));

        // NifTomador deve ser a última tag do tcDadosTomador (após Contato).
        tomador.AddChild(AddTag(TipoCampo.Str, "", "NifTomador", 1, 40, Ocorrencia.NaoObrigatoria, nota.Tomador.DocEstrangeiro));

        return tomador;
    }

    protected override XElement WriteValoresRps(NotaServico nota)
    {
        var valores = base.WriteValoresRps(nota);

        if (nota.Servico.Valores.CstPisCofins.IsEmpty() || nota.Servico.Valores.TipoRetencaoPisCofins.IsEmpty()) return valores;

        var infoPisCofins = new XElement("InfoPisCofins");
        infoPisCofins.AddChild(AddTag(TipoCampo.StrNumber, "", "CST", 2, 2, Ocorrencia.Obrigatoria, nota.Servico.Valores.CstPisCofins));
        infoPisCofins.AddChild(AddTag(TipoCampo.StrNumber, "", "tpRetPisCofins", 1, 1, Ocorrencia.Obrigatoria, nota.Servico.Valores.TipoRetencaoPisCofins));
        valores.AddChild(infoPisCofins);

        return valores;
    }

    protected override XElement? WriteIntermediarioRps(NotaServico nota)
    {
        if (nota.Intermediario.CpfCnpj.IsEmpty()) return null;

        var intermediario = new XElement("Intermediario");
        var ideIntermediario = new XElement("IdentificacaoIntermediario");
        intermediario.Add(ideIntermediario);

        var cpfCnpj = new XElement("CpfCnpj");
        ideIntermediario.Add(cpfCnpj);

        cpfCnpj.AddChild(AdicionarTagCNPJCPF("", "Cpf", "Cnpj", nota.Intermediario.CpfCnpj));

        ideIntermediario.AddChild(AddTag(TipoCampo.Str, "", "InscricaoMunicipal", 1, 15, Ocorrencia.NaoObrigatoria, nota.Intermediario.InscricaoMunicipal));
        ideIntermediario.AddChild(AddTag(TipoCampo.Str, "", "InscricaoEstadual", 1, 20, Ocorrencia.NaoObrigatoria, nota.Intermediario.InscricaoEstadual));

        intermediario.AddChild(AddTag(TipoCampo.Str, "", "RazaoSocial", 1, 150, Ocorrencia.Obrigatoria, nota.Intermediario.RazaoSocial));
        intermediario.AddChild(AddTag(TipoCampo.StrNumber, "", "CodigoMunicipio", 7, 7, Ocorrencia.Obrigatoria, nota.Intermediario.CodigoMunicipio));

        return intermediario;
    }

    protected override XElement? WriteConstrucaoCivilRps(NotaServico nota)
    {
        var obra = nota.ConstrucaoCivil;
        var possuiEndereco = !obra.LogradouroObra.IsEmpty();

        if (obra.ArtObra.IsEmpty() && obra.CodigoObra.IsEmpty() && !possuiEndereco) return null;

        var construcao = new XElement("ConstrucaoCivil");

        construcao.AddChild(AddTag(TipoCampo.Str, "", "CodigoObra", 1, 30, Ocorrencia.NaoObrigatoria, obra.CodigoObra));
        construcao.AddChild(AddTag(TipoCampo.Str, "", "Art", 1, 30, Ocorrencia.NaoObrigatoria, obra.ArtObra));

        if (!possuiEndereco) return construcao;

        var enderecoObra = new XElement("EnderecoObra");

        if (!obra.CidadeExteriorObra.IsEmpty())
        {
            var endExt = new XElement("endExt");
            endExt.AddChild(AddTag(TipoCampo.Str, "", "cEndPost", 1, 11, Ocorrencia.Obrigatoria, obra.CepObra));
            endExt.AddChild(AddTag(TipoCampo.Str, "", "xCidade", 1, 60, Ocorrencia.Obrigatoria, obra.CidadeExteriorObra));
            endExt.AddChild(AddTag(TipoCampo.Str, "", "xEstProvReg", 1, 60, Ocorrencia.Obrigatoria, obra.EstadoRegiaoExteriorObra));
            enderecoObra.AddChild(endExt);
        }
        else
        {
            enderecoObra.AddChild(AddTag(TipoCampo.StrNumber, "", "CEP", 8, 8, Ocorrencia.Obrigatoria, obra.CepObra));
        }

        enderecoObra.AddChild(AddTag(TipoCampo.Str, "", "xLgr", 1, 255, Ocorrencia.Obrigatoria, obra.LogradouroObra));
        enderecoObra.AddChild(AddTag(TipoCampo.Str, "", "nro", 1, 60, Ocorrencia.Obrigatoria, obra.NumeroObra));
        enderecoObra.AddChild(AddTag(TipoCampo.Str, "", "xCpl", 1, 156, Ocorrencia.NaoObrigatoria, obra.ComplementoObra));
        enderecoObra.AddChild(AddTag(TipoCampo.Str, "", "xBairro", 1, 60, Ocorrencia.Obrigatoria, obra.BairroObra));

        construcao.AddChild(enderecoObra);

        return construcao;
    }

    protected override void LoadTomador(NotaServico nota, XElement rpsRoot)
    {
        base.LoadTomador(nota, rpsRoot);

        var rootTomador = rpsRoot.ElementAnyNs("Tomador");
        if (rootTomador == null) return;

        nota.Tomador.DocEstrangeiro = rootTomador.ElementAnyNs("NifTomador")?.GetValue<string>() ?? string.Empty;
    }

    protected override XElement WriteRps(NotaServico nota)
    {
        var rootRps = new XElement("Rps");

        var infServico = new XElement("InfDeclaracaoPrestacaoServico", new XAttribute("Id", $"R{nota.IdentificacaoRps.Numero.OnlyNumbers()}"));
        rootRps.Add(infServico);

        infServico.Add(WriteRpsRps(nota));

        infServico.AddChild(AddTag(TipoCampo.Dat, "", "Competencia", 10, 10, Ocorrencia.Obrigatoria, nota.Competencia));

        infServico.AddChild(WriteServicosRps(nota));
        infServico.AddChild(WritePrestadorRps(nota));
        infServico.AddChild(WriteTomadorRps(nota));
        infServico.AddChild(WriteIntermediarioRps(nota));
        infServico.AddChild(WriteConstrucaoCivilRps(nota));

        var regimeEspecialTributacao = nota.RegimeEspecialTributacao == RegimeEspecialTributacao.SimplesNacional
                ? "6"
                : ((int)nota.RegimeEspecialTributacao).ToString();

        bool optanteSimplesNacional = false;

        switch (nota.RegimeEspecialTributacao)
        {
            case RegimeEspecialTributacao.SimplesNacional:
            case RegimeEspecialTributacao.MicroEmpresarioIndividual:
            case RegimeEspecialTributacao.MicroEmpresarioEmpresaPP:
                optanteSimplesNacional = true;
                break;
        }

        if (nota.RegimeEspecialTributacao != RegimeEspecialTributacao.Nenhum)
            infServico.AddChild(AddTag(TipoCampo.Int, "", "RegimeEspecialTributacao", 1, 1, Ocorrencia.NaoObrigatoria, regimeEspecialTributacao));

        infServico.AddChild(AddTag(TipoCampo.Int, "", "OptanteSimplesNacional", 1, 1, Ocorrencia.Obrigatoria, optanteSimplesNacional ? 1 : 2));
        infServico.AddChild(AddTag(TipoCampo.Int, "", "IncentivoFiscal", 1, 1, Ocorrencia.Obrigatoria, nota.IncentivadorCultural == NFSeSimNao.Sim ? 1 : 2));

        var IBSCBS = WriteIBSCBSRps(nota);

        if (IBSCBS != null)
            infServico.AddChild(IBSCBS);

        return rootRps;
    }
    XElement? WriteIBSCBSRps(NotaServico nota)
    {
        var info = nota.Servico.Valores.IBSCBS;
        if (info == null) return null;

        var ibsCbs = new XElement("IBSCBS");

        ibsCbs.AddChild(AddTag(TipoCampo.StrNumber, "", "finNFSe", 1, 1, Ocorrencia.Obrigatoria, info.FinalidadeNFSe));
        ibsCbs.AddChild(AddTag(TipoCampo.StrNumber, "", "indFinal", 1, 1, Ocorrencia.NaoObrigatoria, info.IndicadorFinal));
        ibsCbs.AddChild(AddTag(TipoCampo.StrNumber, "", "cIndOp", 6, 6, Ocorrencia.Obrigatoria, info.CodigoIndicadorOperacao));
        ibsCbs.AddChild(AddTag(TipoCampo.StrNumber, "", "tpOper", 1, 1, Ocorrencia.NaoObrigatoria, info.TipoOperacao));

        var referencias = info.ReferenciasNFSe?.Where(x => !x.IsEmpty()).ToList();
        if (referencias?.Count > 0)
        {
            var gRefNFSe = new XElement("gRefNFSe");

            foreach (var referencia in referencias)
                gRefNFSe.AddChild(AddTag(TipoCampo.Str, "", "refNFSe", 50, 50, Ocorrencia.Obrigatoria, referencia));

            ibsCbs.AddChild(gRefNFSe);
        }

        ibsCbs.AddChild(AddTag(TipoCampo.StrNumber, "", "tpEnteGov", 1, 1, Ocorrencia.NaoObrigatoria, info.TipoEnteGov));
        ibsCbs.AddChild(AddTag(TipoCampo.StrNumber, "", "indDest", 1, 1, Ocorrencia.Obrigatoria, info.IndicadorDestinatario));

        var valores = new XElement("valores");

        var gReeRepRes = WriteReeRepResRps(info.Valores.ReembolsoRepasseRessarcimento);
        if (gReeRepRes != null)
            valores.AddChild(gReeRepRes);

        var trib = new XElement("trib");
        var gIbsCbs = new XElement("gIBSCBS");
        gIbsCbs.AddChild(AddTag(TipoCampo.StrNumber, "", "CST", 3, 3, Ocorrencia.Obrigatoria, info.Valores.Tributos.SituacaoClassificacao.CodigoSituacaoTributaria));
        gIbsCbs.AddChild(AddTag(TipoCampo.StrNumber, "", "cClassTrib", 6, 6, Ocorrencia.Obrigatoria, info.Valores.Tributos.SituacaoClassificacao.CodigoClassificacaoTributaria));
        trib.AddChild(gIbsCbs);
        valores.AddChild(trib);
        ibsCbs.AddChild(valores);

        return ibsCbs;
    }

    XElement? WriteReeRepResRps(InfoReeRepRes? reeRepRes)
    {
        if (reeRepRes?.Documentos == null || reeRepRes.Documentos.Count == 0) return null;

        var gReeRepRes = new XElement("gReeRepRes");

        foreach (var documento in reeRepRes.Documentos)
        {
            var documentos = new XElement("documentos");

            if (documento.DocumentoDFeNacional != null)
            {
                var dFe = new XElement("dFeNacional");
                dFe.AddChild(AddTag(TipoCampo.StrNumber, "", "tipoChaveDFe", 1, 1, Ocorrencia.Obrigatoria, documento.DocumentoDFeNacional.TipoChaveDFe));
                dFe.AddChild(AddTag(TipoCampo.Str, "", "xTipoChaveDFe", 1, 255, Ocorrencia.NaoObrigatoria, documento.DocumentoDFeNacional.DescricaoTipoChaveDFe));
                dFe.AddChild(AddTag(TipoCampo.Str, "", "chaveDFe", 1, 50, Ocorrencia.Obrigatoria, documento.DocumentoDFeNacional.ChaveDFe));
                documentos.AddChild(dFe);
            }
            else if (documento.DocumentoFiscalOutro != null)
            {
                var docFiscal = new XElement("docFiscalOutro");
                docFiscal.AddChild(AddTag(TipoCampo.StrNumber, "", "cMunDocFiscal", 7, 7, Ocorrencia.Obrigatoria, documento.DocumentoFiscalOutro.CodigoMunicipioDocumentoFiscal));
                docFiscal.AddChild(AddTag(TipoCampo.Str, "", "nDocFiscal", 1, 255, Ocorrencia.Obrigatoria, documento.DocumentoFiscalOutro.NumeroDocumentoFiscal));
                docFiscal.AddChild(AddTag(TipoCampo.Str, "", "xDocFiscal", 1, 255, Ocorrencia.Obrigatoria, documento.DocumentoFiscalOutro.DescricaoDocumentoFiscal));
                documentos.AddChild(docFiscal);
            }
            else if (documento.DocumentoOutro != null)
            {
                var docOutro = new XElement("docOutro");
                docOutro.AddChild(AddTag(TipoCampo.Str, "", "nDoc", 1, 255, Ocorrencia.Obrigatoria, documento.DocumentoOutro.NumeroDocumento));
                docOutro.AddChild(AddTag(TipoCampo.Str, "", "xDoc", 1, 255, Ocorrencia.Obrigatoria, documento.DocumentoOutro.DescricaoDocumento));
                documentos.AddChild(docOutro);
            }
            else
            {
                continue;
            }

            if (documento.Fornecedor != null)
            {
                var fornec = new XElement("fornec");

                if (!documento.Fornecedor.Cnpj.IsEmpty())
                    fornec.AddChild(AddTag(TipoCampo.StrNumber, "", "CNPJ", 14, 14, Ocorrencia.Obrigatoria, documento.Fornecedor.Cnpj));
                else if (!documento.Fornecedor.Cpf.IsEmpty())
                    fornec.AddChild(AddTag(TipoCampo.StrNumber, "", "CPF", 11, 11, Ocorrencia.Obrigatoria, documento.Fornecedor.Cpf));
                else if (!documento.Fornecedor.Nif.IsEmpty())
                    fornec.AddChild(AddTag(TipoCampo.Str, "", "NIF", 1, 40, Ocorrencia.Obrigatoria, documento.Fornecedor.Nif));
                else if (!documento.Fornecedor.CodigoNaoNif.IsEmpty())
                    fornec.AddChild(AddTag(TipoCampo.StrNumber, "", "cNaoNIF", 1, 1, Ocorrencia.Obrigatoria, documento.Fornecedor.CodigoNaoNif));

                fornec.AddChild(AddTag(TipoCampo.Str, "", "xNome", 1, 150, Ocorrencia.Obrigatoria, documento.Fornecedor.Nome));

                documentos.AddChild(fornec);
            }

            documentos.AddChild(AddTag(TipoCampo.Dat, "", "dtEmiDoc", 10, 10, Ocorrencia.Obrigatoria, documento.DataEmissaoDocumento));
            documentos.AddChild(AddTag(TipoCampo.Dat, "", "dtCompDoc", 10, 10, Ocorrencia.Obrigatoria, documento.DataCompetenciaDocumento));
            documentos.AddChild(AddTag(TipoCampo.StrNumber, "", "tpReeRepRes", 2, 2, Ocorrencia.Obrigatoria, documento.TipoReeRepRes));
            documentos.AddChild(AddTag(TipoCampo.Str, "", "xTpReeRepRes", 1, 150, Ocorrencia.NaoObrigatoria, documento.DescricaoTipoReeRepRes));
            documentos.AddChild(AddTag(TipoCampo.De2, "", "vlrReeRepRes", 1, 15, Ocorrencia.Obrigatoria, documento.ValorReeRepRes));

            gReeRepRes.Add(documentos);
        }

        return gReeRepRes.HasElements ? gReeRepRes : null;
    }

    protected override void TratarRetornoEnviarSincrono(RetornoEnviar retornoWebservice, NotaServicoCollection notas)
    {
        var xmlRet = XDocument.Parse(retornoWebservice.XmlRetorno);
        MensagemErro(retornoWebservice, xmlRet, "EnviarLoteRpsSincronoResposta");
        if (retornoWebservice.Erros.Count != 0) return;

        retornoWebservice.Data = xmlRet.Root?.ElementAnyNs("DataRecebimento")?.GetValue<DateTime>() ?? DateTime.MinValue;

        MensagemErro(retornoWebservice, xmlRet, "EnviarLoteRpsSincronoResposta");

        var listaNfse = xmlRet.Root.ElementAnyNs("ListaNfse");

        if (listaNfse is null)
        {
            retornoWebservice.Erros.Add(new EventoRetorno { Codigo = "0", Descricao = "Lista de NFSe não encontrada! (ListaNfse)" });
            return;
        }

        retornoWebservice.Sucesso = true;

        foreach (var compNfse in listaNfse.ElementsAnyNs("CompNfse"))
        {            
            var nfse = compNfse.ElementAnyNs("Nfse").ElementAnyNs("InfNfse");
            var numeroNFSe = nfse.ElementAnyNs("Numero")?.GetValue<string>() ?? string.Empty;
            var chaveNfSe = nfse.ElementAnyNs("CodigoVerificacao")?.GetValue<string>() ?? string.Empty;
            var dataNfSe = nfse.ElementAnyNs("DataEmissao")?.GetValue<DateTime>() ?? DateTime.Now;
            var numeroRps = nfse.ElementAnyNs("DeclaracaoPrestacaoServico")?
                .ElementAnyNs("InfDeclaracaoPrestacaoServico")?
                .ElementAnyNs("Rps")?
                .ElementAnyNs("IdentificacaoRps")?
                .ElementAnyNs("Numero").GetValue<string>() ?? string.Empty;

            retornoWebservice.Protocolo = nfse.ElementAnyNs("CodigoVerificacao")?.GetValue<string>() ?? string.Empty;

            GravarNFSeEmDisco(compNfse.AsString(true), $"NFSe-{numeroNFSe}-{chaveNfSe}-.xml", dataNfSe);

            var nota = notas.FirstOrDefault(x => x.IdentificacaoRps.Numero == numeroRps);
            if (nota == null)
            {
                nota = notas.Load(compNfse.ToString());
            }
            else
            {
                nota.IdentificacaoNFSe.Numero = numeroNFSe;
                nota.IdentificacaoNFSe.Chave = chaveNfSe;
                nota.IdentificacaoNFSe.DataEmissao = dataNfSe;
                nota.XmlOriginal = compNfse.ToString();
            }

            nota.Protocolo = retornoWebservice.Protocolo;
        }
    }
    protected override IServiceClient GetClient(TipoUrl tipo)
    {
        return new WebIss2ServiceClient(this, tipo);
    }

    #endregion Methods
}